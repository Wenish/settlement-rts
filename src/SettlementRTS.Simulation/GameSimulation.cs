namespace SettlementRTS.Simulation;

public sealed class GameSimulation
{
    public const double FixedDeltaSeconds = 0.05;
    private readonly Dictionary<int, Entity> _entities = new();
    private readonly Dictionary<int, Player> _players = new();
    private readonly Dictionary<int, Team> _teams = new();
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
    public IReadOnlyDictionary<int, Team> Teams => _teams;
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

    public void AddPlayer(int id, string name, bool isHuman, int? teamId = null)
    {
        var resolvedTeamId = teamId ?? id;
        if (_players.TryGetValue(id, out var previous))
        {
            if (_teams.TryGetValue(previous.TeamId, out var oldTeam))
            {
                oldTeam.RemovePlayer(id);
                if (oldTeam.PlayerIds.Count == 0) _teams.Remove(previous.TeamId);
            }
        }
        var player = new Player { Id = id, Name = name, IsHuman = isHuman, TeamId = resolvedTeamId };
        _players[id] = player;
        if (!_teams.TryGetValue(resolvedTeamId, out var team))
            _teams[resolvedTeamId] = team = new Team { Id = resolvedTeamId };
        team.AddPlayer(id);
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
            Profession = UnitDefinitions.All.TryGetValue(kind, out var unitDefinition)
                ? unitDefinition.Profession
                : Profession.None,
        };
        _entities[entity.Id] = entity;
        if (_players.TryGetValue(owner, out var player) && entity.Profession != Profession.None)
            player.ChangePopulation(entity.Profession, 1);
        if (BuildingDefinitions.All.ContainsKey(kind))
            RecalculateTerritory();
        return entity;
    }

    public bool RemoveEntity(int id)
    {
        if (!_entities.Remove(id, out var entity)) return false;
        if (entity.AssignedWorkerId is int assignedId && _entities.TryGetValue(assignedId, out var assignedEntity))
        {
            if (entity.Profession != Profession.None)
            {
                if (assignedEntity.AssignedWorkerIds.Contains(entity.Id))
                {
                    assignedEntity.RemoveAssignedWorker(entity.Id);
                    assignedEntity.AssignedWorkerId = assignedEntity.AssignedWorkerIds.Order()
                        .Select(workerId => (int?)workerId).FirstOrDefault();
                }
                else if (assignedEntity.AssignedWorkerId == entity.Id)
                    assignedEntity.AssignedWorkerId = null; // Entity was a worker.
            }
            else
            {
                var workerIds = entity.AssignedWorkerIds.Append(entity.AssignedWorkerId ?? -1)
                    .Where(workerId => workerId >= 0).Distinct().Order().ToArray();
                foreach (var workerId in workerIds)
                {
                    if (!_entities.TryGetValue(workerId, out var worker)) continue;
                    worker.AssignedWorkerId = null;
                    SetProfession(worker, Profession.FreeSettler);
                }
                entity.ClearAssignedWorkers();
                entity.AssignedWorkerId = null;
            }
        }
        if (_players.TryGetValue(entity.OwnerPlayerId, out var owner) && entity.Profession != Profession.None)
        {
            owner.ChangePopulation(entity.Profession, -1);
        }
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
        if (!IsFinite(position) || !BuildingDefinitions.All.TryGetValue(kind, out var definition)) return false;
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
        var center = new Vec2(left + definition.FootprintWidth * 0.5, top + definition.FootprintHeight * 0.5);
        foreach (var recipe in definition.Recipes.Where(recipe => recipe.RequiredResourceNode is not null))
        {
            var radiusSquared = recipe.ResourceSearchRadius * recipe.ResourceSearchRadius;
            if (!_entities.Values.Any(entity => entity.Kind == recipe.RequiredResourceNode &&
                                                entity.Position.LengthSquaredTo(center) <= radiusSquared))
                return false;
        }
        return !_entities.Values.Any(e =>
            !IsNaturalResource(e.Kind) &&
            Math.Abs(e.Position.X - (left + definition.FootprintWidth * 0.5)) < definition.FootprintWidth &&
            Math.Abs(e.Position.Y - (top + definition.FootprintHeight * 0.5)) < definition.FootprintHeight);
    }

    public void Start() => State = MatchState.Running;

    public bool SubmitCommand(IGameCommand command)
    {
        if (command is null || State != MatchState.Running) return false;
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
            SetConstructionPriorityCommand value => SetConstructionPriority(value),
            SetWorkforceAssignmentCommand value => SetWorkforceAssignment(value),
            SetProductionPriorityCommand value => SetProductionPriority(value),
            _ => false,
        };
    }

    private bool PlaceBuilding(PlaceBuildingCommand command)
    {
        if (!_players.ContainsKey(command.PlayerId) ||
            !BuildingDefinitions.All.TryGetValue(command.BuildingKind, out var definition) ||
            !IsFinite(command.Position)) return false;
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
        var left = (int)Math.Floor(command.Position.X);
        var top = (int)Math.Floor(command.Position.Y);
        for (var y = top; y < top + definition.FootprintHeight; y++)
            for (var x = left; x < left + definition.FootprintWidth; x++)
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
            if (IsNaturalResource(entity.Kind)) continue;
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
            !BuildingDefinitions.All.ContainsKey(entity.Kind))
            return false;
        RemoveEntity(entity.Id);
        RecalculateBlockedSpace();
        return true;
    }

    private bool MoveUnits(MoveUnitsCommand command)
    {
        if (!IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: false) ||
            !IsFinite(command.Destination) || !IsInsideMap(command.Destination)) return false;
        foreach (var entity in command.UnitIds.Select(id => _entities[id]))
        {
            entity.MoveTarget = command.Destination;
            entity.AttackTargetId = null;
            entity.CurrentTask = "Moving";
        }
        return true;
    }

    private bool AttackTarget(AttackTargetCommand command)
    {
        if (!_entities.TryGetValue(command.TargetId, out var target) ||
            target.OwnerPlayerId == command.PlayerId || AreAllied(command.PlayerId, target.OwnerPlayerId) ||
            IsNaturalResource(target.Kind) || target.Kind == EntityKind.ConstructionSite ||
            !IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: true)) return false;
        foreach (var unit in command.UnitIds.Select(id => _entities[id]))
        {
            unit.AttackTargetId = target.Id;
            unit.MoveTarget = target.Position;
            unit.CurrentTask = "Attacking";
        }
        return true;
    }

    private bool AttackMove(AttackMoveCommand command)
    {
        if (!IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: true) ||
            !IsFinite(command.Destination) || !IsInsideMap(command.Destination)) return false;
        foreach (var unit in command.UnitIds.Select(id => _entities[id]))
        {
            unit.MoveTarget = command.Destination;
            unit.AttackTargetId = null;
            unit.CurrentTask = "Attack moving";
        }
        return true;
    }

    private bool StopUnits(StopUnitsCommand command)
    {
        if (!IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: false)) return false;
        foreach (var unit in command.UnitIds.Select(id => _entities[id]))
        {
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
            barracks.Kind != EntityKind.Barracks || !barracks.IsEnabled ||
            !UnitDefinitions.All.TryGetValue(command.UnitKind, out var definition) ||
            definition.Profession != Profession.Soldier) return false;
        var freeSettler = _entities.Values.OrderBy(e => e.Id).FirstOrDefault(e =>
            e.OwnerPlayerId == command.PlayerId && e.Profession == Profession.FreeSettler &&
            e.AssignedWorkerId == null);
        var inventory = barracks.Inventory;
        foreach (var cost in definition.RecruitmentCosts)
            if (inventory.Get(cost.Key) < cost.Value) return false;
        if (freeSettler == null) return false;
        foreach (var cost in definition.RecruitmentCosts)
            inventory.TryRemove(cost.Key, cost.Value);
        var unit = AddEntity(command.UnitKind, command.PlayerId, barracks.Position, definition.Health);
        unit.CurrentTask = "Idle";
        RemoveEntity(freeSettler.Id);
        return true;
    }

    private bool SetBuildingEnabled(SetBuildingEnabledCommand command)
    {
        if (!_entities.TryGetValue(command.BuildingId, out var building) ||
            building.OwnerPlayerId != command.PlayerId ||
            !BuildingDefinitions.All.TryGetValue(building.Kind, out var definition) ||
            definition.Recipes.Count == 0) return false;
        building.IsEnabled = command.Enabled;
        building.CurrentTask = command.Enabled ? "Enabled" : "Disabled";
        return true;
    }

    private bool SetConstructionPriority(SetConstructionPriorityCommand command)
    {
        if (command.Priority is < 0 or > 1000 ||
            !_entities.TryGetValue(command.ConstructionSiteId, out var site) ||
            site.OwnerPlayerId != command.PlayerId || site.Kind != EntityKind.ConstructionSite ||
            site.ConstructionKind is not { } kind || !BuildingDefinitions.All.ContainsKey(kind))
            return false;
        site.ConstructionPriority = command.Priority;
        return true;
    }

    private bool SetProductionPriority(SetProductionPriorityCommand command)
    {
        if (command.Priority is < 0 or > 1000 ||
            !_entities.TryGetValue(command.BuildingId, out var building) ||
            building.OwnerPlayerId != command.PlayerId ||
            !BuildingDefinitions.All.TryGetValue(building.Kind, out var definition) ||
            definition.Recipes.Count == 0) return false;
        building.ProductionPriority = command.Priority;
        return true;
    }

    private bool SetWorkforceAssignment(SetWorkforceAssignmentCommand command)
    {
        if (!_entities.TryGetValue(command.BuildingId, out var building) ||
            building.OwnerPlayerId != command.PlayerId ||
            !BuildingDefinitions.All.TryGetValue(building.Kind, out var definition) ||
            definition.WorkerRequirement == 0) return false;
        if (command.WorkerId is null)
        {
            var workerIds = building.AssignedWorkerIds.Append(building.AssignedWorkerId ?? -1)
                .Where(workerId => workerId >= 0).Distinct().Order().ToArray();
            foreach (var oldId in workerIds)
            {
                if (!_entities.TryGetValue(oldId, out var oldWorker)) continue;
                oldWorker.AssignedWorkerId = null;
                SetProfession(oldWorker, Profession.FreeSettler);
            }
            building.ClearAssignedWorkers();
            building.AssignedWorkerId = null;
            return true;
        }
        if (!_entities.TryGetValue(command.WorkerId.Value, out var worker) ||
            worker.OwnerPlayerId != command.PlayerId ||
            worker.Profession != Profession.FreeSettler ||
            worker.AssignedWorkerId != null ||
            building.AssignedWorkerIds.Count >= definition.WorkerRequirement) return false;
        building.AddAssignedWorker(worker.Id);
        building.AssignedWorkerId ??= worker.Id;
        worker.AssignedWorkerId = building.Id;
        SetProfession(worker, definition.WorkerProfession);
        return true;
    }

    private void SetProfession(Entity entity, Profession profession)
    {
        if (entity.Profession == profession) return;
        if (_players.TryGetValue(entity.OwnerPlayerId, out var player))
            player.ChangeProfession(entity.Profession, profession);
        entity.Profession = profession;
    }

    private bool IsValidUnitSelection(int playerId, int[]? unitIds, bool militaryOnly)
    {
        if (unitIds is null || unitIds.Length == 0 || unitIds.Distinct().Count() != unitIds.Length)
            return false;
        foreach (var id in unitIds)
        {
            if (!_entities.TryGetValue(id, out var entity) || entity.OwnerPlayerId != playerId ||
                !UnitDefinitions.All.ContainsKey(entity.Kind)) return false;
            if (militaryOnly && UnitDefinitions.All[entity.Kind].AttackDamage <= 0) return false;
        }
        return true;
    }

    private bool AreAllied(int playerId, int otherPlayerId) =>
        playerId != otherPlayerId && _players.TryGetValue(playerId, out var player) &&
        _players.TryGetValue(otherPlayerId, out var other) && player.TeamId == other.TeamId;

    private bool IsInsideMap(Vec2 position) =>
        position.X >= 0 && position.Y >= 0 && position.X < Width && position.Y < Height;

    private static bool IsFinite(Vec2 position) =>
        double.IsFinite(position.X) && double.IsFinite(position.Y);

    private static bool IsNaturalResource(EntityKind kind) =>
        kind is EntityKind.Tree or EntityKind.StoneDeposit or EntityKind.CoalDeposit or
            EntityKind.IronOreDeposit or EntityKind.GoldOreDeposit;

    private bool HasRequiredResourceNode(Entity building, ProductionRecipe recipe)
    {
        if (recipe.RequiredResourceNode is not { } node) return true;
        if (!BuildingDefinitions.All.TryGetValue(building.Kind, out var definition)) return false;
        var center = new Vec2(building.Position.X + definition.FootprintWidth * 0.5,
            building.Position.Y + definition.FootprintHeight * 0.5);
        var radiusSquared = recipe.ResourceSearchRadius * recipe.ResourceSearchRadius;
        return _entities.Values.Any(entity => entity.Kind == node &&
                                              entity.Position.LengthSquaredTo(center) <= radiusSquared);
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
            var speed = UnitDefinitions.All.TryGetValue(entity.Kind, out var unitDefinition)
                ? unitDefinition.MovementSpeed
                : 2.0;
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
        foreach (var site in _entities.Values.Where(e => e.Kind == EntityKind.ConstructionSite)
                     .OrderByDescending(e => e.ConstructionPriority).ThenBy(e => e.Id).ToList())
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
                var duration = site.ConstructionKind is { } kind &&
                               BuildingDefinitions.All.TryGetValue(kind, out var definition)
                    ? definition.ConstructionDuration
                    : 10.0;
                site.ConstructionProgress += FixedDeltaSeconds / duration;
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
                     BuildingDefinitions.All.ContainsKey(e.Kind) &&
                     BuildingDefinitions.All[e.Kind].Recipes.Count > 0)
                     .OrderByDescending(e => e.ProductionPriority).ThenBy(e => e.Id).ToList())
        {
            var definition = BuildingDefinitions.All[building.Kind];
            var staffCount = building.AssignedWorkerIds.Count;
            if (staffCount == 0 && building.AssignedWorkerId != null) staffCount = 1;
            if (!building.IsEnabled || staffCount < definition.WorkerRequirement) continue;
            var recipe = definition.Recipes.FirstOrDefault(candidate =>
                candidate.Inputs.All(input => building.Inventory.Get(input.Key) >= input.Value) &&
                HasRequiredResourceNode(building, candidate) &&
                (candidate.RequiredTool is not { } tool ||
                 building.Inventory.Get(tool) > 0 ||
                 building.AssignedWorkerIds.Any(workerId =>
                     _entities.TryGetValue(workerId, out var worker) && worker.Inventory.Get(tool) > 0)));
            if (recipe is null)
            {
                building.CurrentTask = "MissingResources";
                continue;
            }
            building.CurrentTask = "Operational";
            building.ProductionProgress += FixedDeltaSeconds / definition.ProductionDuration;
            if (building.ProductionProgress < 1) continue;
            building.ProductionProgress = 0;
            foreach (var input in recipe.Inputs)
                building.Inventory.TryRemove(input.Key, input.Value);
            foreach (var output in recipe.Outputs)
                building.Inventory.Add(output.Key, output.Value);
        }
    }

    private void UpdateCombat()
    {
        foreach (var attacker in _entities.Values.Where(e =>
            UnitDefinitions.All.TryGetValue(e.Kind, out var definition) && definition.AttackDamage > 0).ToList())
        {
            var definition = UnitDefinitions.All[attacker.Kind];
            if (attacker.AttackCooldown > 0)
                attacker.AttackCooldown -= FixedDeltaSeconds;
            if (attacker.AttackTargetId is not int targetId ||
                !_entities.TryGetValue(targetId, out var target)) continue;
            var range = definition.AttackRange;
            if (attacker.Position.LengthSquaredTo(target.Position) > range * range)
            {
                attacker.MoveTarget = target.Position;
                continue;
            }
            attacker.MoveTarget = null;
            if (attacker.AttackCooldown > 0) continue;
            target.Health -= definition.AttackDamage;
            attacker.AttackCooldown = definition.AttackCooldownSeconds;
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
        var remainingTeams = _players.Values.Where(p => !p.IsDefeated).Select(p => p.TeamId).Distinct().ToList();
        if (remainingTeams.Count <= 1 && _teams.Count > 1)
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
