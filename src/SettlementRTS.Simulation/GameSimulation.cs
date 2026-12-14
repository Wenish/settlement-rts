namespace SettlementRTS.Simulation;

public sealed class GameSimulation
{
    public const double FixedDeltaSeconds = 0.05;
    private readonly Dictionary<int, Entity> _entities = new();
    private readonly Dictionary<int, Player> _players = new();
    private readonly Dictionary<int, TransportJob> _transportJobs = new();
    private readonly Random _random;
    private readonly int[,] _territory;
    private readonly bool[,] _blocked;
    private int _nextEntityId = 1;
    private int _nextJobId = 1;

    public int Tick { get; private set; }
    public MatchState State { get; private set; } = MatchState.Configuring;
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyDictionary<int, Entity> Entities => _entities;
    public IReadOnlyDictionary<int, Player> Players => _players;
    public IReadOnlyDictionary<int, TransportJob> TransportJobs => _transportJobs;
    public int Seed { get; }

    public GameSimulation(int width = 64, int height = 64, int seed = 12345)
    {
        Width = width;
        Height = height;
        Seed = seed;
        _random = new Random(seed);
        _territory = new int[width, height];
        _blocked = new bool[width, height];
    }

    public void AddPlayer(int id, string name, bool isHuman)
    {
        _players[id] = new Player { Id = id, Name = name, IsHuman = isHuman };
        State = MatchState.Configuring;
    }

    public Entity AddEntity(EntityKind kind, int owner, Vec2 position, int health = 100)
    {
        var entity = new Entity
        {
            Id = _nextEntityId++,
            Kind = kind,
            OwnerPlayerId = owner,
            Position = position,
            Health = health,
            MaxHealth = health,
        };
        _entities[entity.Id] = entity;
        if (BuildingDefinitions.All.ContainsKey(kind))
            RecalculateTerritory();
        return entity;
    }

    public bool RemoveEntity(int id)
    {
        if (!_entities.Remove(id, out var entity)) return false;
        foreach (var job in _transportJobs.Values)
        {
            if (job.SourceEntityId == id || job.DestinationEntityId == id)
                job.State = TransportJobState.Cancelled;
        }
        RecalculateTerritory();
        return true;
    }

    public void SetBlocked(int x, int y, bool blocked)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
            _blocked[x, y] = blocked;
    }

    public void SetTerritory(int x, int y, int playerId)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
            _territory[x, y] = playerId;
    }

    public int GetTerritory(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height ? _territory[x, y] : 0;

    public bool IsBlocked(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height && _blocked[x, y];

    public bool IsValidBuildingPosition(EntityKind kind, int playerId, Vec2 position)
    {
        if (!BuildingDefinitions.All.TryGetValue(kind, out var definition)) return false;
        var left = (int)Math.Floor(position.X);
        var top = (int)Math.Floor(position.Y);
        if (left < 0 || top < 0 || left + definition.FootprintWidth > Width ||
            top + definition.FootprintHeight > Height) return false;
        for (var y = top; y < top + definition.FootprintHeight; y++)
        {
            for (var x = left; x < left + definition.FootprintWidth; x++)
            {
                if (_blocked[x, y] || GetTerritory(x, y) != playerId) return false;
            }
        }
        return !_entities.Values.Any(e =>
            e.Kind is not EntityKind.Tree and not EntityKind.StoneDeposit &&
            Math.Abs(e.Position.X - (left + definition.FootprintWidth * 0.5)) < definition.FootprintWidth &&
            Math.Abs(e.Position.Y - (top + definition.FootprintHeight * 0.5)) < definition.FootprintHeight);
    }

    public void Start() => State = MatchState.Running;

    public bool SubmitCommand(IGameCommand command)
    {
        if (State != MatchState.Running) return false;
        if (!_players.TryGetValue(command.PlayerId, out var player) || player.IsDefeated) return false;
        return ExecuteCommand(command);
    }

    private bool ExecuteCommand(IGameCommand command)
    {
        return command switch
        {
            PlaceBuildingCommand value => PlaceBuilding(value),
            CancelConstructionCommand value => CancelConstruction(value),
            DemolishBuildingCommand value => Demolish(value),
            MoveUnitsCommand value => MoveUnits(value),
            AttackTargetCommand value => AttackTarget(value),
            AttackMoveCommand value => AttackMove(value),
            StopUnitsCommand value => StopUnits(value),
            RecruitUnitCommand value => RecruitUnit(value),
            SetBuildingEnabledCommand value => SetBuildingEnabled(value),
            SetConstructionPriorityCommand value => true,
            _ => false,
        };
    }

    private bool PlaceBuilding(PlaceBuildingCommand command)
    {
        if (!BuildingDefinitions.All.TryGetValue(command.BuildingKind, out var definition)) return false;
        if (!IsValidBuildingPosition(command.BuildingKind, command.PlayerId, command.Position)) return false;

        var storage = _entities.Values
            .Where(e => e.OwnerPlayerId == command.PlayerId &&
                        e.Kind is EntityKind.Headquarters or EntityKind.Storage)
            .ToList();
        foreach (var cost in definition.ConstructionCosts)
        {
            var available = storage.Sum(e => e.Inventory.Get(cost.Key));
            if (available < cost.Value) return false;
        }
        var site = AddEntity(EntityKind.ConstructionSite, command.PlayerId, command.Position, 100);
        site.ConstructionKind = command.BuildingKind;
        site.ConstructionRemaining.Clear();
        foreach (var cost in definition.ConstructionCosts)
            site.ConstructionRemaining[cost.Key] = cost.Value;
        site.CurrentTask = $"Constructing {definition.DisplayName}";
        for (var y = (int)command.Position.Y; y < (int)command.Position.Y + definition.FootprintHeight; y++)
            for (var x = (int)command.Position.X; x < (int)command.Position.X + definition.FootprintWidth; x++)
                SetBlocked(x, y, true);
        return true;
    }

    private bool CancelConstruction(CancelConstructionCommand command)
    {
        if (!_entities.TryGetValue(command.ConstructionSiteId, out var site)) return false;
        if (site.OwnerPlayerId != command.PlayerId || site.Kind != EntityKind.ConstructionSite) return false;
        var knownBuilding = _entities.Values.FirstOrDefault(e =>
            e.OwnerPlayerId == command.PlayerId && e.Kind != EntityKind.ConstructionSite &&
            e.Position == site.Position);
        RemoveEntity(site.Id);
        if (knownBuilding == null) RecalculateBlockedSpace();
        return true;
    }

    private void RecalculateBlockedSpace()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                _blocked[x, y] = false;
        foreach (var entity in _entities.Values)
        {
            if (entity.Kind is EntityKind.Tree or EntityKind.StoneDeposit) continue;
            if (BuildingDefinitions.All.TryGetValue(entity.Kind, out var def))
            {
                for (var y = (int)entity.Position.Y; y < (int)entity.Position.Y + def.FootprintHeight; y++)
                    for (var x = (int)entity.Position.X; x < (int)entity.Position.X + def.FootprintWidth; x++)
                        if (x >= 0 && y >= 0 && x < Width && y < Height) _blocked[x, y] = true;
            }
        }
    }

    private bool Demolish(DemolishBuildingCommand command)
    {
        if (!_entities.TryGetValue(command.BuildingId, out var entity) ||
            entity.OwnerPlayerId != command.PlayerId ||
            entity.Kind is EntityKind.ConstructionSite or EntityKind.Tree or EntityKind.StoneDeposit)
            return false;
        RemoveEntity(entity.Id);
        RecalculateBlockedSpace();
        return true;
    }

    private bool MoveUnits(MoveUnitsCommand command)
    {
        foreach (var id in command.UnitIds)
        {
            if (!_entities.TryGetValue(id, out var entity)) continue;
            if (entity.OwnerPlayerId != command.PlayerId ||
                entity.Kind is not (EntityKind.Swordsman or EntityKind.Archer or EntityKind.Settler or EntityKind.Carrier or EntityKind.Builder))
                continue;
            entity.MoveTarget = command.Destination;
            entity.AttackTargetId = null;
            entity.CurrentTask = "Moving";
        }
        return true;
    }

    private bool AttackTarget(AttackTargetCommand command)
    {
        if (!_entities.TryGetValue(command.TargetId, out var target)) return false;
        foreach (var id in command.UnitIds)
        {
            if (!_entities.TryGetValue(id, out var unit)) continue;
            if (unit.OwnerPlayerId != command.PlayerId ||
                unit.Kind is not (EntityKind.Swordsman or EntityKind.Archer)) continue;
            unit.AttackTargetId = target.Id;
            unit.MoveTarget = target.Position;
            unit.CurrentTask = "Attacking";
        }
        return true;
    }

    private bool AttackMove(AttackMoveCommand command)
    {
        foreach (var id in command.UnitIds)
        {
            if (!_entities.TryGetValue(id, out var unit)) continue;
            if (unit.OwnerPlayerId != command.PlayerId ||
                unit.Kind is not (EntityKind.Swordsman or EntityKind.Archer)) continue;
            unit.MoveTarget = command.Destination;
            unit.AttackTargetId = null;
            unit.CurrentTask = "Attack moving";
        }
        return true;
    }

    private bool StopUnits(StopUnitsCommand command)
    {
        foreach (var id in command.UnitIds)
        {
            if (!_entities.TryGetValue(id, out var unit)) continue;
            if (unit.OwnerPlayerId != command.PlayerId) continue;
            unit.MoveTarget = null;
            unit.AttackTargetId = null;
            unit.CurrentTask = "Idle";
        }
        return true;
    }

    private bool RecruitUnit(RecruitUnitCommand command)
    {
        if (!_entities.TryGetValue(command.BarracksId, out var barracks) ||
            barracks.OwnerPlayerId != command.PlayerId ||
            barracks.Kind != EntityKind.Barracks) return false;
        if (command.UnitKind is not (EntityKind.Swordsman or EntityKind.Archer)) return false;
        var freeSettler = _entities.Values.FirstOrDefault(e =>
            e.OwnerPlayerId == command.PlayerId && e.Kind == EntityKind.Settler &&
            e.AssignedWorkerId == null);
        var weapon = command.UnitKind == EntityKind.Swordsman ? ResourceType.Swords : ResourceType.Bows;
        if (freeSettler == null || !barracks.Inventory.TryRemove(weapon, 1)) return false;
        freeSettler.AssignedWorkerId = freeSettler.Id;
        var unit = AddEntity(command.UnitKind, command.PlayerId, barracks.Position, 100);
        unit.CurrentTask = "Idle";
        RemoveEntity(freeSettler.Id);
        return true;
    }

    private bool SetBuildingEnabled(SetBuildingEnabledCommand command)
    {
        if (!_entities.TryGetValue(command.BuildingId, out var building) ||
            building.OwnerPlayerId != command.PlayerId) return false;
        building.CurrentTask = command.Enabled ? "Enabled" : "Disabled";
        return true;
    }

    public void AdvanceTick()
    {
        if (State != MatchState.Running) return;
        Tick++;
        UpdateMovement();
        UpdateConstruction();
        UpdateProduction();
        UpdateCombat();
        UpdateTransport();
        UpdateVictory();
    }

    private void UpdateMovement()
    {
        foreach (var entity in _entities.Values)
        {
            if (entity.MoveTarget is not { } target) continue;
            var delta = target - entity.Position;
            var distanceSquared = delta.LengthSquaredTo(Vec2.Zero);
            if (distanceSquared <= 0.25)
            {
                entity.Position = target;
                entity.MoveTarget = null;
                continue;
            }
            var speed = entity.Kind == EntityKind.Archer ? 2.2 : 2.0;
            var direction = delta.Normalized();
            var next = entity.Position + direction * (speed * FixedDeltaSeconds);
            if (IsWalkable(next))
                entity.Position = next;
            else
                entity.MoveTarget = FindNearbyWalkable(target);
        }
    }

    private Vec2 FindNearbyWalkable(Vec2 destination)
    {
        for (var radius = 1; radius <= 4; radius++)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var candidate = new Vec2(destination.X + dx, destination.Y + dy);
                    if (IsWalkable(candidate)) return candidate;
                }
            }
        }
        return destination;
    }

    private bool IsWalkable(Vec2 position)
    {
        var x = (int)Math.Floor(position.X);
        var y = (int)Math.Floor(position.Y);
        return x >= 0 && y >= 0 && x < Width && y < Height && !_blocked[x, y];
    }

    private void UpdateConstruction()
    {
        foreach (var site in _entities.Values.Where(e => e.Kind == EntityKind.ConstructionSite).ToList())
        {
            if (site.ConstructionRemaining.Count > 0)
            {
                foreach (var remaining in site.ConstructionRemaining.ToList())
                {
                    var source = _entities.Values.FirstOrDefault(e =>
                        e.OwnerPlayerId == site.OwnerPlayerId &&
                        e.Inventory.Get(remaining.Key) > 0);
                    if (source == null) continue;
                    if (source.Inventory.TryRemove(remaining.Key, 1))
                        site.ConstructionRemaining[remaining.Key] = remaining.Value - 1;
                    if (site.ConstructionRemaining[remaining.Key] == 0)
                        site.ConstructionRemaining.Remove(remaining.Key);
                }
            }
            if (site.ConstructionRemaining.Count == 0)
            {
                site.ConstructionProgress += 1.0 / 200.0;
                if (site.ConstructionProgress >= 1)
                    CompleteConstruction(site);
            }
            else
            {
                site.CurrentTask = "Waiting for " + string.Join(", ",
                    site.ConstructionRemaining.Select(r => $"{r.Value} {r.Key}"));
            }
        }
    }

    private void CompleteConstruction(Entity site)
    {
        var kind = site.ConstructionKind ?? EntityKind.Residence;
        var definition = BuildingDefinitions.All.GetValueOrDefault(kind);
        var completed = AddEntity(kind, site.OwnerPlayerId, site.Position,
            definition?.Health ?? 500);
        completed.CurrentTask = "Operational";
        RemoveEntity(site.Id);
        RecalculateBlockedSpace();
    }

    private void UpdateProduction()
    {
        foreach (var building in _entities.Values.Where(e =>
            e.Kind is EntityKind.Woodcutter or EntityKind.Sawmill or EntityKind.Stonecutter).ToList())
        {
            if (building.CurrentTask == "Disabled" || building.AssignedWorkerId == null)
                continue;
            building.ProductionProgress += FixedDeltaSeconds / 5.0;
            if (building.ProductionProgress < 1) continue;
            building.ProductionProgress = 0;
            if (building.Kind == EntityKind.Woodcutter)
                building.Inventory.Add(ResourceType.Logs, 1);
            else if (building.Kind == EntityKind.Stonecutter)
                building.Inventory.Add(ResourceType.Stone, 1);
            else if (building.Inventory.TryRemove(ResourceType.Logs, 1))
                building.Inventory.Add(ResourceType.Planks, 1);
        }
    }

    private void UpdateCombat()
    {
        foreach (var attacker in _entities.Values.Where(e =>
            e.Kind is EntityKind.Swordsman or EntityKind.Archer).ToList())
        {
            if (attacker.AttackCooldown > 0)
                attacker.AttackCooldown -= FixedDeltaSeconds;
            if (attacker.AttackTargetId is not int targetId ||
                !_entities.TryGetValue(targetId, out var target)) continue;
            var range = attacker.Kind == EntityKind.Archer ? 8.0 : 1.5;
            if (attacker.Position.LengthSquaredTo(target.Position) > range * range)
            {
                attacker.MoveTarget = target.Position;
                continue;
            }
            attacker.MoveTarget = null;
            if (attacker.AttackCooldown > 0) continue;
            target.Health -= attacker.Kind == EntityKind.Archer ? 16 : 22;
            attacker.AttackCooldown = attacker.Kind == EntityKind.Archer ? 1.2 : 0.9;
            if (target.Health <= 0) RemoveEntity(target.Id);
        }
    }

    private void UpdateTransport()
    {
        foreach (var job in _transportJobs.Values.Where(j => j.State != TransportJobState.Completed &&
                                                             j.State != TransportJobState.Cancelled).ToList())
        {
            if (!_entities.TryGetValue(job.SourceEntityId, out var source) ||
                !_entities.TryGetValue(job.DestinationEntityId, out var destination) ||
                job.CarrierEntityId is not int carrierId ||
                !_entities.TryGetValue(carrierId, out var carrier))
            {
                job.State = TransportJobState.Cancelled;
                continue;
            }
            if (job.State == TransportJobState.Pending)
            {
                job.State = TransportJobState.MovingToSource;
                carrier.MoveTarget = source.Position;
            }
            if (job.State == TransportJobState.MovingToSource &&
                carrier.Position.LengthSquaredTo(source.Position) <= 0.25)
            {
                if (!source.Inventory.TryRemove(job.ResourceType, job.Amount))
                {
                    job.State = TransportJobState.Cancelled;
                    continue;
                }
                carrier.Inventory.Add(job.ResourceType, job.Amount);
                job.State = TransportJobState.MovingToDestination;
                carrier.MoveTarget = destination.Position;
            }
            if (job.State == TransportJobState.MovingToDestination &&
                carrier.Position.LengthSquaredTo(destination.Position) <= 0.25)
            {
                carrier.Inventory.TryRemove(job.ResourceType, job.Amount);
                destination.Inventory.Add(job.ResourceType, job.Amount);
                job.State = TransportJobState.Completed;
                carrier.MoveTarget = null;
            }
        }
    }

    private void RecalculateTerritory()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                _territory[x, y] = 0;
        foreach (var influence in _entities.Values.Where(e =>
            BuildingDefinitions.All.ContainsKey(e.Kind)))
        {
            var radius = BuildingDefinitions.All[influence.Kind].TerritoryInfluence;
            var cx = (int)influence.Position.X;
            var cy = (int)influence.Position.Y;
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (x >= 0 && y >= 0 && x < Width && y < Height &&
                        (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius)
                        _territory[x, y] = influence.OwnerPlayerId;
                }
            }
        }
    }

    public void CreateTransportJob(ResourceType resource, int amount, int sourceId, int destinationId, int playerId)
    {
        if (!_entities.TryGetValue(sourceId, out var source) ||
            !_entities.TryGetValue(destinationId, out var destination)) return;
        if (!source.Inventory.TryRemove(resource, amount)) return;
        var carrier = _entities.Values.FirstOrDefault(e =>
            e.OwnerPlayerId == playerId && e.Kind == EntityKind.Carrier &&
            !_transportJobs.Values.Any(j => j.CarrierEntityId == e.Id &&
                                            j.State is not (TransportJobState.Completed or TransportJobState.Cancelled)));
        if (carrier == null)
        {
            source.Inventory.Add(resource, amount);
            return;
        }
        source.Inventory.Add(resource, amount);
        _transportJobs[_nextJobId] = new TransportJob
        {
            Id = _nextJobId++,
            ResourceType = resource,
            Amount = amount,
            SourceEntityId = sourceId,
            DestinationEntityId = destinationId,
            CarrierEntityId = carrier.Id,
            Priority = 100,
        };
    }

    private void UpdateVictory()
    {
        var headquartersExist = _entities.Values.Any(e => e.Kind == EntityKind.Headquarters);
        if (!headquartersExist) return;
        foreach (var player in _players.Values)
        {
            if (!_entities.Values.Any(e => e.OwnerPlayerId == player.Id &&
                                           e.Kind == EntityKind.Headquarters))
                player.IsDefeated = true;
        }
        var remaining = _players.Values.Where(p => !p.IsDefeated).Select(p => p.Id).Distinct().ToList();
        if (remaining.Count <= 1 && _players.Count > 1)
            State = MatchState.Finished;
    }

    public Snapshot CreateSnapshot() => new(Tick,
        _entities.Values.Select(e => new EntitySnapshot(
            e.Id, e.Kind, e.OwnerPlayerId, (float)e.Position.X, (float)e.Position.Y,
            e.Health, e.MaxHealth, e.AttackTargetId)).ToList());

    public void ApplySnapshot(Snapshot snapshot)
    {
        if (snapshot.Tick < Tick) return;
        Tick = snapshot.Tick;
        var ids = snapshot.Entities.Select(e => e.Id).ToHashSet();
        foreach (var id in _entities.Keys.Where(id => !ids.Contains(id)).ToList())
            _entities.Remove(id);
        foreach (var incoming in snapshot.Entities)
        {
            if (!_entities.TryGetValue(incoming.Id, out var entity))
            {
                entity = new Entity { Id = incoming.Id, Kind = incoming.Kind };
                _entities[incoming.Id] = entity;
            }
            entity.OwnerPlayerId = incoming.OwnerPlayerId;
            entity.Position = new Vec2(incoming.X, incoming.Y);
            entity.Health = incoming.Health;
            entity.MaxHealth = incoming.MaxHealth;
            entity.AttackTargetId = incoming.TargetId;
        }
    }
}
