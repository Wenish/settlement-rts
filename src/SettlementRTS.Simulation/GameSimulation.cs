namespace SettlementRTS.Simulation;

public sealed class GameSimulation
{
    public const double FixedDeltaSeconds = 0.05;
    private readonly Dictionary<int, Entity> _entities = new();
    private readonly Dictionary<int, Player> _players = new();
    private readonly Dictionary<int, Team> _teams = new();
    private readonly Dictionary<int, TransportJob> _transportJobs = new();
    private readonly Queue<(int EntityId, int Version)> _pathRequests = new();
    private Random _random;
    private readonly List<MediumAi> _aiControllers = new();
    private readonly List<MatchResult> _resultHistory = new();
    private MatchConfiguration? _matchConfiguration;
    private bool _hasHeadquarters;
    private readonly int[,] _territory;
    private readonly bool[,] _terrainBlocked;
    private readonly bool[,] _blocked;
    private int _nextEntityId = 1;
    private int _nextJobId = 1;
    private const int PathRecalculationBudgetPerTick = 8;

    public int Tick { get; private set; }
    public MatchState State { get; private set; } = MatchState.Configuring;
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyDictionary<int, Entity> Entities => _entities;
    public IReadOnlyDictionary<int, Player> Players => _players;
    public IReadOnlyDictionary<int, Team> Teams => _teams;
    public IReadOnlyDictionary<int, TransportJob> TransportJobs => _transportJobs;
    public MatchResult? Result { get; private set; }
    public IReadOnlyList<MatchResult> ResultHistory => _resultHistory.AsReadOnly();
    public MatchConfiguration? Configuration => _matchConfiguration;
    public int Seed { get; }

    public GameSimulation(int width = 64, int height = 64, int seed = 12345)
    {
        Width = width;
        Height = height;
        Seed = seed;
        _random = new Random(seed);
        _territory = new int[width, height];
        _terrainBlocked = new bool[width, height];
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

    internal void InitializeMatch(MatchConfiguration configuration)
    {
        MatchFactory.Validate(configuration);
        _matchConfiguration = configuration;
        _entities.Clear();
        _players.Clear();
        _teams.Clear();
        _transportJobs.Clear();
        _pathRequests.Clear();
        _aiControllers.Clear();
        Array.Clear(_territory);
        Array.Clear(_terrainBlocked);
        Array.Clear(_blocked);
        GenerateTestMapTerrain(configuration.Seed);
        _nextEntityId = 1;
        _nextJobId = 1;
        Tick = 0;
        Result = null;
        _hasHeadquarters = false;
        _random = new Random(configuration.Seed);

        foreach (var slot in configuration.Players.OrderBy(player => player.Id))
            AddPlayer(slot.Id, slot.Name, slot.IsHuman, slot.TeamId);
        foreach (var slot in configuration.Players.OrderBy(player => player.Id))
        {
            var hq = AddEntity(EntityKind.Headquarters, slot.Id, slot.StartingPosition);
            hq.Inventory.Add(ResourceType.Planks, 48);
            hq.Inventory.Add(ResourceType.Stone, 28);
            hq.Inventory.Add(ResourceType.Swords, 12);
            hq.Inventory.Add(ResourceType.Bows, 8);

            for (var index = 0; index < 8; index++)
            {
                var settler = AddEntity(EntityKind.Settler, slot.Id,
                    new Vec2(slot.StartingPosition.X + 1.5 + index % 3,
                        slot.StartingPosition.Y + 4.5 + index / 3));
                settler.Inventory.Add(ResourceType.Axe, 1);
                settler.Inventory.Add(ResourceType.Pickaxe, 1);
                settler.Inventory.Add(ResourceType.Hammer, 1);
                settler.Inventory.Add(ResourceType.Scythe, 1);
            }
            for (var index = 0; index < 2; index++)
                AddEntity(EntityKind.Carrier, slot.Id,
                    new Vec2(slot.StartingPosition.X + 1.5 + index * 1.5,
                        slot.StartingPosition.Y + 3.5));

            var xDirection = slot.StartingPosition.X < Width * 0.5 ? 1 : -1;
            var yDirection = slot.StartingPosition.Y < Height * 0.5 ? 1 : -1;
            AddEntity(EntityKind.Tree, 0, ClampResourcePosition(slot.StartingPosition +
                new Vec2(xDirection * 7, yDirection * 2)));
            AddEntity(EntityKind.Tree, 0, ClampResourcePosition(slot.StartingPosition +
                new Vec2(xDirection * 4, yDirection * 8)));
            AddEntity(EntityKind.StoneDeposit, 0, ClampResourcePosition(slot.StartingPosition +
                new Vec2(xDirection * 7, yDirection * 7)));
        }
        Start();
        foreach (var slot in configuration.Players.Where(player => !player.IsHuman).OrderBy(player => player.Id))
            _aiControllers.Add(new MediumAi(this, slot.Id, configuration.AiDecisionIntervalTicks));
    }

    private Vec2 ClampResourcePosition(Vec2 position) =>
        new(Math.Clamp(position.X, 1, Width - 2), Math.Clamp(position.Y, 1, Height - 2));

    private void GenerateTestMapTerrain(int seed)
    {
        // A seeded, symmetric rock ridge creates a dependable narrow crossing while
        // leaving broad, unobstructed areas around both starting positions.
        var centerX = Width / 2;
        var centerY = Height / 2;
        for (var y = 1; y < Height - 1; y++)
        {
            if (y == centerY) continue;
            for (var x = centerX - 1; x <= centerX + 1; x++)
                _terrainBlocked[x, y] = true;
        }

        // Small obstacle clusters vary with the match seed without consuming the
        // authoritative simulation RNG stream.
        var mapRandom = new Random(unchecked(seed ^ 0x5E771E));
        for (var side = 0; side < 2; side++)
        {
            var minX = side == 0 ? 9 : centerX + 5;
            var maxX = side == 0 ? centerX - 6 : Width - 9;
            if (maxX < minX) continue;
            for (var cluster = 0; cluster < 7; cluster++)
            {
                var left = mapRandom.Next(minX, maxX + 1);
                var top = mapRandom.Next(10, Math.Max(11, Height - 10));
                var clusterWidth = mapRandom.Next(1, 3);
                var clusterHeight = mapRandom.Next(1, 3);
                for (var y = top; y < Math.Min(Height - 8, top + clusterHeight); y++)
                for (var x = left; x < Math.Min(Width - 8, left + clusterWidth); x++)
                    _terrainBlocked[x, y] = true;
            }
        }
        RecalculateBlockedSpace();
    }

    public bool Restart()
    {
        if (_matchConfiguration is null) return false;
        InitializeMatch(_matchConfiguration);
        return true;
    }

    public Entity AddEntity(EntityKind kind, int owner, Vec2 position, int? health = null)
    {
        var maxHealth = health ??
            (BuildingDefinitions.All.TryGetValue(kind, out var buildingDefinition) ? buildingDefinition.Health :
                UnitDefinitions.All.TryGetValue(kind, out var healthDefinition) ? healthDefinition.Health : 100);
        var entity = new Entity
        {
            Id = _nextEntityId++,
            Kind = kind,
            OwnerPlayerId = owner,
            Position = position,
            Health = maxHealth,
            MaxHealth = maxHealth,
            Profession = UnitDefinitions.All.TryGetValue(kind, out var unitDefinition)
                ? unitDefinition.Profession
                : Profession.None,
        };
        _entities[entity.Id] = entity;
        if (kind == EntityKind.Headquarters) _hasHeadquarters = true;
        if (_players.TryGetValue(owner, out var player) && entity.Profession != Profession.None)
            player.ChangePopulation(entity.Profession, 1);
        if (BuildingDefinitions.All.ContainsKey(kind))
        {
            RecalculateBlockedSpace();
            RecalculateTerritory();
        }
        return entity;
    }

    public bool RemoveEntity(int id)
    {
        if (!_entities.TryGetValue(id, out var entity)) return false;
        foreach (var job in _transportJobs.Values.Where(job =>
                     job.State is not (TransportJobState.Completed or TransportJobState.Cancelled) &&
                     (job.SourceEntityId == id || job.DestinationEntityId == id || job.CarrierEntityId == id))
                     .OrderBy(job => job.Id).ToList())
            HandleTransportEntityRemoval(job, entity);
        _entities.Remove(id);
        foreach (var attacker in _entities.Values.Where(entity => entity.AttackTargetId == id))
        {
            attacker.AttackTargetId = null;
            attacker.SetPath([]);
            attacker.PathRequestVersion++;
            if (attacker.IsAttackMoving && attacker.AttackMoveDestination is { } destination)
            {
                attacker.MoveTarget = destination;
                attacker.CurrentTask = "Attack moving";
                RequestPath(attacker);
            }
            else
            {
                attacker.MoveTarget = null;
                attacker.CurrentTask = "Idle";
            }
        }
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
        if (BuildingDefinitions.All.ContainsKey(entity.Kind) || entity.Kind == EntityKind.ConstructionSite)
            RecalculateBlockedSpace();
        RecalculateTerritory();
        return true;
    }

    private void HandleTransportEntityRemoval(TransportJob job, Entity removed)
    {
        if (job.CarrierEntityId == removed.Id)
        {
            ReturnTransportCargo(job, removed);
            _entities.GetValueOrDefault(job.SourceEntityId)?.Inventory.ReleaseReservations(job.Id);
            job.CarrierEntityId = null;
            job.State = TransportJobState.Reserved;
            if (!TryReserveJobSource(job))
                CancelTransportJob(job);
            return;
        }

        if (job.SourceEntityId == removed.Id &&
            job.State is not (TransportJobState.MovingToDestination or TransportJobState.Delivering))
        {
            if (!TransferReservedSourceBeforeRemoval(job, removed) &&
                !TryReassignSource(job, removed.Id))
                CancelTransportJob(job);
        }
        if (job.DestinationEntityId == removed.Id)
        {
            if (removed.Kind == EntityKind.ConstructionSite || !TryReassignDestination(job, removed.Id))
                CancelTransportJob(job);
        }
    }

    private bool TransferReservedSourceBeforeRemoval(TransportJob job, Entity source)
        {
            if (!source.Inventory.ConsumeOutgoingReservation(job.Id, job.ResourceType, job.Amount))
                return false;
            var replacement = _entities.Values.Where(entity => entity.Id != source.Id &&
                    entity.Id != job.DestinationEntityId && entity.OwnerPlayerId == job.OwnerPlayerId)
                .OrderBy(entity => entity.Kind is EntityKind.Headquarters or EntityKind.Storage ? 0 : 1)
                .ThenBy(entity => entity.Id).FirstOrDefault();
            if (replacement is null)
            {
                if (_players.TryGetValue(job.OwnerPlayerId, out var owner))
                    owner.Inventory.Add(job.ResourceType, job.Amount);
                CancelTransportJob(job);
                return true;
            }
            replacement.Inventory.Add(job.ResourceType, job.Amount);
            job.SourceEntityId = replacement.Id;
            if (!replacement.Inventory.TryReserveOutgoing(job.Id, job.ResourceType, job.Amount))
                return false;
            if (job.State == TransportJobState.MovingToSource &&
                job.CarrierEntityId is int carrierId && _entities.TryGetValue(carrierId, out var carrier))
            {
                carrier.MoveTarget = replacement.Position;
                RequestPath(carrier);
            }
            return true;
    }

    private void ReturnTransportCargo(TransportJob job, Entity carrier)
    {
        if (carrier.Inventory.Get(job.ResourceType) < job.Amount) return;
        if (!carrier.Inventory.TryRemove(job.ResourceType, job.Amount)) return;
        var recipient = _entities.GetValueOrDefault(job.SourceEntityId);
        if (recipient is null || recipient.Id == carrier.Id)
            recipient = _entities.Values.Where(entity => entity.OwnerPlayerId == job.OwnerPlayerId &&
                    entity.Id != carrier.Id && entity.Kind is EntityKind.Headquarters or EntityKind.Storage)
                .OrderBy(entity => entity.Id).FirstOrDefault();
        if (recipient is not null) recipient.Inventory.Add(job.ResourceType, job.Amount);
        else if (_players.TryGetValue(job.OwnerPlayerId, out var owner))
            owner.Inventory.Add(job.ResourceType, job.Amount);
        else carrier.Inventory.Add(job.ResourceType, job.Amount);
    }

    public void SetBlocked(int x, int y, bool blocked)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
        {
            if (_terrainBlocked[x, y] == blocked) return;
            _terrainBlocked[x, y] = blocked;
            RecalculateBlockedSpace();
        }
    }

    public bool IsDestinationReachable(Vec2 origin, Vec2 destination) =>
        GridNavigation.TryFindPath(Width, Height, IsBlocked, origin, destination, out _);

    public IReadOnlyList<Vec2> GetReachableDestinations(Vec2 origin) =>
        GridNavigation.GetReachableCells(Width, Height, IsBlocked, origin);

    public void SetTerritory(int x, int y, int playerId)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
            _territory[x, y] = playerId;
    }

    public int GetTerritory(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height ? _territory[x, y] : 0;

    public bool IsBlocked(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height && _blocked[x, y];

    public bool IsTerrainBlocked(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height && _terrainBlocked[x, y];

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
            CreateTransportJobCommand value => CreateTransportJob(value),
            _ => false,
        };
    }

    private bool CreateTransportJob(CreateTransportJobCommand command) =>
        CreateTransportJob(command.ResourceType, command.Amount, command.SourceEntityId,
            command.DestinationEntityId, command.PlayerId);

    private bool PlaceBuilding(PlaceBuildingCommand command)
    {
        if (!_players.ContainsKey(command.PlayerId) ||
            !BuildingDefinitions.All.TryGetValue(command.BuildingKind, out var definition) ||
            !IsFinite(command.Position)) return false;
        if (!IsValidBuildingPosition(command.BuildingKind, command.PlayerId, command.Position)) return false;

        var site = AddEntity(EntityKind.ConstructionSite, command.PlayerId, command.Position, 100);
        site.ConstructionKind = command.BuildingKind;
        site.ConstructionRemaining.Clear();
        foreach (var cost in definition.ConstructionCosts)
            site.ConstructionRemaining[cost.Key] = cost.Value;
        site.CurrentTask = $"Constructing {definition.DisplayName}";
        RecalculateBlockedSpace();
        ScheduleConstructionDeliveries(site);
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
        var changed = false;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                changed |= _blocked[x, y] != _terrainBlocked[x, y];
                _blocked[x, y] = _terrainBlocked[x, y];
            }
        foreach (var entity in _entities.Values)
        {
            var buildingKind = entity.Kind == EntityKind.ConstructionSite
                ? entity.ConstructionKind
                : entity.Kind;
            if (buildingKind is { } kind && BuildingDefinitions.All.TryGetValue(kind, out var def))
            {
                for (var y = (int)entity.Position.Y; y < (int)entity.Position.Y + def.FootprintHeight; y++)
                    for (var x = (int)entity.Position.X; x < (int)entity.Position.X + def.FootprintWidth; x++)
                        if (x >= 0 && y >= 0 && x < Width && y < Height)
                        {
                            changed |= !_blocked[x, y];
                            _blocked[x, y] = true;
                        }
            }
        }
        if (changed) NavigationChanged();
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
        if (command.UnitIds.Any(id =>
                !IsDestinationReachable(_entities[id].Position, command.Destination))) return false;
        foreach (var entity in command.UnitIds.Order().Select(id => _entities[id]))
        {
            entity.MoveTarget = command.Destination;
            entity.AttackTargetId = null;
            entity.IsAttackMoving = false;
            entity.AttackMoveDestination = null;
            entity.CurrentTask = "Moving";
            RequestPath(entity);
        }
        return true;
    }

    private bool AttackTarget(AttackTargetCommand command)
    {
        if (!_entities.TryGetValue(command.TargetId, out var target) ||
            target.OwnerPlayerId == command.PlayerId || AreAllied(command.PlayerId, target.OwnerPlayerId) ||
            IsNaturalResource(target.Kind) || target.Kind == EntityKind.ConstructionSite ||
            !IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: true)) return false;
        foreach (var unit in command.UnitIds.Order().Select(id => _entities[id]))
        {
            unit.AttackTargetId = target.Id;
            unit.IsAttackMoving = false;
            unit.AttackMoveDestination = null;
            unit.MoveTarget = null;
            unit.SetPath([]);
            unit.PathRequestVersion++;
            unit.CurrentTask = "Attacking";
        }
        return true;
    }

    private bool AttackMove(AttackMoveCommand command)
    {
        if (!IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: true) ||
            !IsFinite(command.Destination) || !IsInsideMap(command.Destination)) return false;
        if (command.UnitIds.Any(id =>
                !IsDestinationReachable(_entities[id].Position, command.Destination))) return false;
        foreach (var unit in command.UnitIds.Order().Select(id => _entities[id]))
        {
            unit.MoveTarget = command.Destination;
            unit.AttackTargetId = null;
            unit.IsAttackMoving = true;
            unit.AttackMoveDestination = command.Destination;
            unit.CurrentTask = "Attack moving";
            RequestPath(unit);
        }
        return true;
    }

    private bool StopUnits(StopUnitsCommand command)
    {
        if (!IsValidUnitSelection(command.PlayerId, command.UnitIds, militaryOnly: false)) return false;
        foreach (var unit in command.UnitIds.Order().Select(id => _entities[id]))
        {
            unit.MoveTarget = null;
            unit.AttackTargetId = null;
            unit.IsAttackMoving = false;
            unit.AttackMoveDestination = null;
            unit.SetPath([]);
            unit.PathRequestVersion++;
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
            if (inventory.GetAvailable(cost.Key) < cost.Value) return false;
        if (freeSettler == null) return false;
        foreach (var cost in definition.RecruitmentCosts)
            inventory.TryRemove(cost.Key, cost.Value);
        var unit = AddEntity(command.UnitKind, command.PlayerId,
            FindUnitSpawnPosition(barracks), definition.Health);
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
            building.OwnerPlayerId != command.PlayerId) return false;
        var isConstructionSite = building.Kind == EntityKind.ConstructionSite &&
                                 building.ConstructionKind is { } constructionKind &&
                                 BuildingDefinitions.All.ContainsKey(constructionKind);
        if (!isConstructionSite &&
            (!BuildingDefinitions.All.TryGetValue(building.Kind, out var definition) ||
             definition.WorkerRequirement == 0)) return false;
        var requiredProfession = isConstructionSite ? Profession.Builder :
            BuildingDefinitions.All[building.Kind].WorkerProfession;
        var workerCapacity = isConstructionSite ? 1 : BuildingDefinitions.All[building.Kind].WorkerRequirement;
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
            building.AssignedWorkerIds.Count >= workerCapacity) return false;
        building.AddAssignedWorker(worker.Id);
        building.AssignedWorkerId ??= worker.Id;
        worker.AssignedWorkerId = building.Id;
        SetProfession(worker, requiredProfession);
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
        foreach (var ai in _aiControllers) ai.Advance();
        ProcessPathRequests();
        UpdateMovement();
        UpdateConstruction();
        UpdateProduction();
        UpdateCombat();
        UpdateTransport();
        UpdateVictory();
    }

    private void UpdateMovement()
    {
        foreach (var entity in _entities.Values.Where(entity => entity.MoveTarget is not null)
                     .OrderBy(entity => entity.Id).ToArray())
        {
            if (entity.MoveTarget is not { } target) continue;
            if (entity.PathIndex >= entity.Path.Count)
            {
                if (!entity.PathRequestPending || entity.PathRequestedDestination != target) RequestPath(entity);
                continue;
            }
            var waypoint = entity.Path[entity.PathIndex];
            var delta = waypoint - entity.Position;
            var distance = Math.Sqrt(delta.LengthSquaredTo(Vec2.Zero));
            var speed = UnitDefinitions.All.TryGetValue(entity.Kind, out var unitDefinition)
                ? unitDefinition.MovementSpeed
                : 2.0;
            var step = speed * FixedDeltaSeconds;
            if (distance <= step)
            {
                if (HasUnitCollision(entity, waypoint))
                {
                    if (entity.PathIndex != entity.Path.Count - 1) continue;
                    var alternatives = new[]
                    {
                        waypoint + new Vec2(0, -0.45), waypoint + new Vec2(-0.45, 0),
                        waypoint + new Vec2(0.45, 0), waypoint + new Vec2(0, 0.45),
                    };
                    var safePosition = alternatives.Where(candidate =>
                            IsWalkable(entity, candidate) && !HasUnitCollision(entity, candidate))
                        .Select(candidate => (Vec2?)candidate).FirstOrDefault();
                    if (safePosition is null) continue;
                    entity.Position = safePosition.Value;
                    entity.MoveTarget = null;
                    entity.SetPath([]);
                    if (entity.AttackTargetId is null)
                        entity.CurrentTask = entity.IsAttackMoving ? "Attack moving" : "Idle";
                    continue;
                }
                entity.Position = waypoint;
                entity.PathIndex++;
                if (entity.PathIndex >= entity.Path.Count)
                {
                    entity.MoveTarget = null;
                    if (entity.AttackTargetId is null)
                        entity.CurrentTask = entity.IsAttackMoving ? "Attack moving" : "Idle";
                }
                continue;
            }
            var direction = delta.Normalized();
            var next = entity.Position + direction * step;
            if (!IsWalkable(entity, next) && !CanEnterBlockedDestination(entity, next) ||
                HasUnitCollision(entity, next))
            {
                var perpendicular = new Vec2(-direction.Y, direction.X) * 0.45;
                var alternate = entity.Position + direction * step + perpendicular;
                if ((!IsWalkable(entity, alternate) && !CanEnterBlockedDestination(entity, alternate)) ||
                    HasUnitCollision(entity, alternate))
                {
                    alternate = entity.Position + direction * step - perpendicular;
                    if ((!IsWalkable(entity, alternate) && !CanEnterBlockedDestination(entity, alternate)) ||
                        HasUnitCollision(entity, alternate)) continue;
                }
                next = alternate;
                if (entity.PathIndex == entity.Path.Count - 1 &&
                    next.LengthSquaredTo(target) <= 0.25)
                {
                    entity.Position = next;
                    entity.MoveTarget = null;
                    entity.SetPath([]);
                    if (entity.AttackTargetId is null)
                        entity.CurrentTask = entity.IsAttackMoving ? "Attack moving" : "Idle";
                    continue;
                }
            }
            entity.Position = next;
        }
    }

    private bool HasUnitCollision(Entity moving, Vec2 candidate) =>
        _entities.Values.Where(entity => entity.Id != moving.Id &&
                UnitDefinitions.All.ContainsKey(entity.Kind))
            .Any(entity =>
            {
                var minimumDistance = moving.Kind == EntityKind.Carrier || entity.Kind == EntityKind.Carrier
                    ? 0.18
                    : 0.4;
                return entity.Position.LengthSquaredTo(candidate) < minimumDistance * minimumDistance;
            });

    private Vec2 FindUnitSpawnPosition(Entity building)
    {
        if (!BuildingDefinitions.All.TryGetValue(building.Kind, out var definition))
            return building.Position;
        var left = (int)Math.Floor(building.Position.X);
        var top = (int)Math.Floor(building.Position.Y);
        var candidates = new List<Vec2>();
        for (var y = Math.Max(0, top - 1); y <= Math.Min(Height - 1, top + definition.FootprintHeight); y++)
        for (var x = Math.Max(0, left - 1); x <= Math.Min(Width - 1, left + definition.FootprintWidth); x++)
        {
            var position = new Vec2(x + 0.5, y + 0.5);
            if (IsWalkable(building, position)) candidates.Add(position);
        }
        var center = new Vec2(left + definition.FootprintWidth * 0.5,
            top + definition.FootprintHeight * 0.5);
        return candidates.OrderBy(position => position.LengthSquaredTo(center))
            .ThenBy(position => position.Y).ThenBy(position => position.X)
            .FirstOrDefault(building.Position);
    }

    private bool IsWalkable(Entity entity, Vec2 position)
    {
        var x = (int)Math.Floor(position.X);
        var y = (int)Math.Floor(position.Y);
        return x >= 0 && y >= 0 && x < Width && y < Height && !IsBlockedFor(entity, x, y);
    }

    private bool CanEnterBlockedDestination(Entity entity, Vec2 position)
    {
        var x = (int)Math.Floor(position.X);
        var y = (int)Math.Floor(position.Y);
        return entity.Kind == EntityKind.Carrier && entity.MoveTarget is { } destination &&
               x >= 0 && y >= 0 && x < Width && y < Height && !_terrainBlocked[x, y] &&
               position.LengthSquaredTo(destination) <= 0.3 * 0.3;
    }

    private bool IsBlockedFor(Entity entity, int x, int y) =>
        entity.Kind == EntityKind.Carrier ? _terrainBlocked[x, y] : _blocked[x, y];

    private void RequestPath(Entity entity)
    {
        entity.SetPath([]);
        entity.PathRequestVersion++;
        entity.PathRequestPending = true;
        entity.PathRequestedDestination = entity.MoveTarget;
        _pathRequests.Enqueue((entity.Id, entity.PathRequestVersion));
    }

    private void ProcessPathRequests()
    {
        var processed = 0;
        while (_pathRequests.Count > 0 && processed < PathRecalculationBudgetPerTick)
        {
            var request = _pathRequests.Dequeue();
            if (!_entities.TryGetValue(request.EntityId, out var entity) ||
                entity.PathRequestVersion != request.Version || entity.MoveTarget is not { } destination)
                continue;
            entity.PathRequestPending = false;
            processed++;
            if (GridNavigation.TryFindPath(Width, Height, (x, y) => IsBlockedFor(entity, x, y),
                    entity.Position, destination, out var path,
                    allowBlockedDestination: entity.Kind == EntityKind.Carrier))
                entity.SetPath(path);
            else
                entity.MoveTarget = null;
        }
    }

    private void NavigationChanged()
    {
        foreach (var entity in _entities.Values.Where(entity => entity.MoveTarget is not null)
                     .OrderBy(entity => entity.Id))
            RequestPath(entity);
    }

    private void UpdateConstruction()
    {
        foreach (var site in _entities.Values.Where(e => e.Kind == EntityKind.ConstructionSite)
                     .OrderByDescending(e => e.ConstructionPriority).ThenBy(e => e.Id).ToList())
        {
            foreach (var remaining in site.ConstructionRemaining.ToList())
            {
                var delivered = Math.Min(remaining.Value, site.Inventory.GetAvailable(remaining.Key));
                if (delivered <= 0) continue;
                site.Inventory.TryRemove(remaining.Key, delivered);
                var missing = remaining.Value - delivered;
                if (missing == 0) site.ConstructionRemaining.Remove(remaining.Key);
                else site.ConstructionRemaining[remaining.Key] = missing;
            }
            ScheduleConstructionDeliveries(site);
            if (site.ConstructionRemaining.Count == 0 && site.AssignedWorkerIds.Any(workerId =>
                    _entities.TryGetValue(workerId, out var worker) && worker.Profession == Profession.Builder))
            {
                var duration = site.ConstructionKind is { } kind &&
                               BuildingDefinitions.All.TryGetValue(kind, out var definition)
                    ? definition.ConstructionDuration
                    : 10.0;
                site.ConstructionProgress += FixedDeltaSeconds / duration;
                if (site.ConstructionProgress >= 1)
                    CompleteConstruction(site);
            }
            else if (site.ConstructionRemaining.Count == 0)
                site.CurrentTask = "MissingBuilder";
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
            var qualifiedWorkers = building.AssignedWorkerIds.Count(workerId =>
                _entities.TryGetValue(workerId, out var worker) &&
                worker.Profession == definition.WorkerProfession &&
                worker.AssignedWorkerId == building.Id);
            if (!building.IsEnabled) continue;
            if (qualifiedWorkers < definition.WorkerRequirement)
            {
                building.CurrentTask = "MissingWorkers";
                continue;
            }
            var recipe = definition.Recipes.FirstOrDefault(candidate =>
                candidate.Inputs.All(input => building.Inventory.GetAvailable(input.Key) >= input.Value) &&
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
            if (recipe.Inputs.Any(input => building.Inventory.GetAvailable(input.Key) < input.Value))
            {
                building.CurrentTask = "MissingResources";
                continue;
            }
            foreach (var input in recipe.Inputs)
                if (!building.Inventory.TryRemove(input.Key, input.Value))
                    throw new InvalidOperationException("Validated production input became unavailable during a tick.");
            foreach (var output in recipe.Outputs)
                building.Inventory.Add(output.Key, output.Value);
        }
    }

    private void UpdateCombat()
    {
        foreach (var attacker in _entities.Values.Where(e =>
                     UnitDefinitions.All.TryGetValue(e.Kind, out var definition) && definition.AttackDamage > 0)
                     .OrderBy(e => e.Id).ToList())
        {
            var definition = UnitDefinitions.All[attacker.Kind];
            if (attacker.AttackCooldown > 0)
                attacker.AttackCooldown = Math.Max(0, attacker.AttackCooldown - FixedDeltaSeconds);
            if (attacker.AttackTargetId is null && attacker.IsAttackMoving)
            {
                var automaticTarget = _entities.Values.Where(candidate =>
                        candidate.OwnerPlayerId != attacker.OwnerPlayerId &&
                        !AreAllied(attacker.OwnerPlayerId, candidate.OwnerPlayerId) &&
                        UnitDefinitions.All.TryGetValue(candidate.Kind, out var candidateDefinition) &&
                        candidateDefinition.AttackDamage > 0 &&
                        attacker.Position.LengthSquaredTo(candidate.Position) <=
                        definition.AttackRange * definition.AttackRange)
                    .OrderBy(candidate => attacker.Position.LengthSquaredTo(candidate.Position))
                    .ThenBy(candidate => candidate.Id).FirstOrDefault();
                if (automaticTarget is not null)
                {
                    attacker.AttackTargetId = automaticTarget.Id;
                    attacker.MoveTarget = null;
                    attacker.SetPath([]);
                    attacker.PathRequestVersion++;
                    attacker.CurrentTask = "Attacking";
                }
            }
            if (attacker.AttackTargetId is not int targetId ||
                !_entities.TryGetValue(targetId, out var target)) continue;
            if (target.OwnerPlayerId == attacker.OwnerPlayerId || AreAllied(attacker.OwnerPlayerId, target.OwnerPlayerId))
            {
                attacker.AttackTargetId = null;
                if (attacker.IsAttackMoving && attacker.AttackMoveDestination is { } destination)
                {
                    attacker.MoveTarget = destination;
                    RequestPath(attacker);
                    attacker.CurrentTask = "Attack moving";
                }
                else
                {
                    attacker.MoveTarget = null;
                    attacker.CurrentTask = "Idle";
                }
                continue;
            }
            var range = definition.AttackRange;
            if (attacker.Position.LengthSquaredTo(target.Position) > range * range)
            {
                if (attacker.MoveTarget is null &&
                    FindAttackApproach(attacker, target, range) is { } approach)
                {
                    attacker.MoveTarget = approach;
                    RequestPath(attacker);
                }
                continue;
            }
            attacker.MoveTarget = null;
            attacker.SetPath([]);
            if (attacker.AttackCooldown > 0.0000001) continue;
            target.Health -= definition.AttackDamage;
            attacker.AttackCooldown = definition.AttackCooldownSeconds;
            if (target.Health <= 0) RemoveEntity(target.Id);
        }
    }

    private Vec2? FindAttackApproach(Entity attacker, Entity target, double range)
    {
        var candidates = GetReachableDestinations(attacker.Position)
            .Where(position => position.LengthSquaredTo(target.Position) <= range * range)
            .OrderBy(position => position.LengthSquaredTo(attacker.Position))
            .ThenBy(position => position.Y).ThenBy(position => position.X);
        foreach (var candidate in candidates)
            if (GridNavigation.TryFindPath(Width, Height, IsBlocked, attacker.Position, candidate, out _))
                return candidate;
        return null;
    }

    private void UpdateTransport()
    {
        foreach (var job in _transportJobs.Values.Where(j => j.State != TransportJobState.Completed &&
                                                             j.State != TransportJobState.Cancelled).ToList())
        {
            if (!_entities.TryGetValue(job.DestinationEntityId, out var destination))
            {
                if (!TryReassignDestination(job, job.DestinationEntityId))
                    CancelTransportJob(job);
                continue;
            }
            if (job.State is TransportJobState.Pending or TransportJobState.Reserved)
            {
                if (!_entities.TryGetValue(job.SourceEntityId, out var source) && !TryReassignSource(job, job.SourceEntityId))
                {
                    CancelTransportJob(job);
                    continue;
                }
                if (!_entities.TryGetValue(job.SourceEntityId, out source))
                {
                    CancelTransportJob(job);
                    continue;
                }
                if (job.CarrierEntityId is not int carrierId || !_entities.TryGetValue(carrierId, out var carrier))
                {
                    carrier = FindAvailableCarrier(job.OwnerPlayerId, job.Id);
                    if (carrier is null)
                    {
                        job.State = TransportJobState.Reserved;
                        continue;
                    }
                    job.CarrierEntityId = carrier.Id;
                }
                job.State = TransportJobState.MovingToSource;
                carrier.MoveTarget = source.Position;
                RequestPath(carrier);
            }
            if (job.CarrierEntityId is not int assignedCarrierId ||
                !_entities.TryGetValue(assignedCarrierId, out var assignedCarrier))
            {
                job.CarrierEntityId = null;
                job.State = TransportJobState.Reserved;
                continue;
            }
            if (job.State == TransportJobState.MovingToSource &&
                _entities.TryGetValue(job.SourceEntityId, out var sourceEntity) &&
                assignedCarrier.Position.LengthSquaredTo(sourceEntity.Position) <= 0.25)
            {
                if (!sourceEntity.Inventory.ConsumeOutgoingReservation(job.Id, job.ResourceType, job.Amount))
                {
                    if (!TryReassignSource(job, sourceEntity.Id))
                        CancelTransportJob(job);
                    continue;
                }
                assignedCarrier.Inventory.Add(job.ResourceType, job.Amount);
                job.State = TransportJobState.MovingToDestination;
                assignedCarrier.MoveTarget = destination.Position;
                RequestPath(assignedCarrier);
            }
            if (job.State == TransportJobState.MovingToDestination &&
                assignedCarrier.Position.LengthSquaredTo(destination.Position) <= 0.25)
            {
                if (!assignedCarrier.Inventory.TryRemove(job.ResourceType, job.Amount) ||
                    !destination.Inventory.ConsumeIncomingReservation(job.Id, job.ResourceType, job.Amount))
                {
                    CancelTransportJob(job);
                    continue;
                }
                job.State = TransportJobState.Completed;
                assignedCarrier.MoveTarget = null;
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

    private bool CreateTransportJob(ResourceType resource, int amount, int sourceId, int destinationId, int playerId)
    {
        if (!_entities.TryGetValue(sourceId, out var source) ||
            !_entities.TryGetValue(destinationId, out var destination) ||
            amount <= 0 || source.OwnerPlayerId != playerId || destination.OwnerPlayerId != playerId ||
            source.Id == destination.Id) return false;
        var id = _nextJobId;
        if (!source.Inventory.TryReserveOutgoing(id, resource, amount) ||
            !destination.Inventory.TryReserveIncoming(id, resource, amount))
        {
            source.Inventory.ReleaseReservations(id);
            destination.Inventory.ReleaseReservations(id);
            return false;
        }
        var job = new TransportJob
        {
            Id = id,
            ResourceType = resource,
            Amount = amount,
            SourceEntityId = sourceId,
            DestinationEntityId = destinationId,
            OwnerPlayerId = playerId,
            CarrierEntityId = FindAvailableCarrier(playerId, id)?.Id,
            Priority = 100,
            State = TransportJobState.Reserved,
        };
        _nextJobId++;
        _transportJobs[job.Id] = job;
        return true;
    }

    private Entity? FindAvailableCarrier(int playerId, int jobId) =>
        _entities.Values.Where(entity => entity.OwnerPlayerId == playerId && entity.Kind == EntityKind.Carrier &&
            !_transportJobs.Values.Any(job => job.Id != jobId && job.CarrierEntityId == entity.Id &&
                job.State is not (TransportJobState.Completed or TransportJobState.Cancelled)))
            .OrderBy(entity => entity.Id).FirstOrDefault();

    private bool TryReserveJobSource(TransportJob job)
    {
        return _entities.TryGetValue(job.SourceEntityId, out var source) &&
               source.Inventory.TryReserveOutgoing(job.Id, job.ResourceType, job.Amount);
    }

    private bool TryReassignSource(TransportJob job, int excludedId)
    {
        _entities.GetValueOrDefault(job.SourceEntityId)?.Inventory.ReleaseReservations(job.Id);
        var source = _entities.Values.Where(entity => entity.Id != excludedId &&
                entity.OwnerPlayerId == job.OwnerPlayerId &&
                entity.Inventory.GetAvailable(job.ResourceType) >= job.Amount)
            .OrderBy(entity => entity.Position.LengthSquaredTo(
                _entities.GetValueOrDefault(job.DestinationEntityId)?.Position ?? Vec2.Zero))
            .ThenBy(entity => entity.Id).FirstOrDefault();
        if (source is null || !source.Inventory.TryReserveOutgoing(job.Id, job.ResourceType, job.Amount))
            return false;
        job.SourceEntityId = source.Id;
        if (job.State == TransportJobState.MovingToSource &&
            job.CarrierEntityId is int carrierId && _entities.TryGetValue(carrierId, out var carrier))
        {
            carrier.MoveTarget = source.Position;
            RequestPath(carrier);
        }
        return true;
    }

    private bool TryReassignDestination(TransportJob job, int excludedId)
    {
        _entities.GetValueOrDefault(job.DestinationEntityId)?.Inventory.ReleaseReservations(job.Id);
        var destination = _entities.Values.Where(entity => entity.Id != excludedId &&
                entity.Id != job.SourceEntityId && entity.OwnerPlayerId == job.OwnerPlayerId &&
                entity.Kind is EntityKind.Headquarters or EntityKind.Storage)
            .OrderBy(entity => entity.Position.LengthSquaredTo(
                _entities.GetValueOrDefault(job.SourceEntityId)?.Position ?? Vec2.Zero))
            .ThenBy(entity => entity.Id).FirstOrDefault();
        if (destination is null || !destination.Inventory.TryReserveIncoming(job.Id, job.ResourceType, job.Amount))
            return false;
        job.DestinationEntityId = destination.Id;
        if (job.State == TransportJobState.MovingToDestination &&
            job.CarrierEntityId is int carrierId && _entities.TryGetValue(carrierId, out var carrier))
        {
            carrier.MoveTarget = destination.Position;
            RequestPath(carrier);
        }
        return true;
    }

    private void CancelTransportJob(TransportJob job)
    {
        if (job.CarrierEntityId is int carrierId && _entities.TryGetValue(carrierId, out var carrier))
        {
            ReturnTransportCargo(job, carrier);
            carrier.MoveTarget = null;
        }
        _entities.GetValueOrDefault(job.SourceEntityId)?.Inventory.ReleaseReservations(job.Id);
        _entities.GetValueOrDefault(job.DestinationEntityId)?.Inventory.ReleaseReservations(job.Id);
        job.State = TransportJobState.Cancelled;
    }

    private void ScheduleConstructionDeliveries(Entity site)
    {
        foreach (var remaining in site.ConstructionRemaining.OrderBy(pair => pair.Key).ToList())
        {
            var covered = site.Inventory.Get(remaining.Key) + site.Inventory.GetReservedIncoming(remaining.Key);
            var need = remaining.Value - covered;
            while (need > 0)
            {
                var source = _entities.Values.Where(entity => entity.Id != site.Id &&
                        entity.OwnerPlayerId == site.OwnerPlayerId &&
                        entity.Inventory.GetAvailable(remaining.Key) > 0)
                    .OrderBy(entity => entity.Position.LengthSquaredTo(site.Position))
                    .ThenBy(entity => entity.Id).FirstOrDefault();
                if (source is null) break;
                var amount = Math.Min(need, source.Inventory.GetAvailable(remaining.Key));
                if (!CreateTransportJob(remaining.Key, amount, source.Id, site.Id, site.OwnerPlayerId)) break;
                need -= amount;
            }
        }
    }

    private void UpdateVictory()
    {
        if (!_hasHeadquarters) return;
        foreach (var player in _players.Values.OrderBy(player => player.Id))
        {
            if (!_entities.Values.Any(e => e.OwnerPlayerId == player.Id &&
                                           e.Kind == EntityKind.Headquarters))
                player.IsDefeated = true;
        }
        var remainingTeams = _players.Values.Where(player => !player.IsDefeated)
            .Select(player => player.TeamId).Distinct().Order().ToArray();
        if (remainingTeams.Length > 1) return;

        var winner = remainingTeams.Length == 1 ? remainingTeams[0] : (int?)null;
        var result = new MatchResult(
            _matchConfiguration ?? CreateAdHocResultConfiguration(),
            Tick,
            winner,
            winner is null
                ? Array.AsReadOnly(Array.Empty<int>())
                : Array.AsReadOnly(_players.Values.Where(player => !player.IsDefeated && player.TeamId == winner)
                    .Select(player => player.Id).Order().ToArray()),
            Array.AsReadOnly(_players.Values.OrderBy(player => player.Id).Select(player => new MatchPlayerResult(
                player.Id,
                player.IsDefeated,
                _entities.Values.Count(entity => entity.OwnerPlayerId == player.Id &&
                                                  UnitDefinitions.All.ContainsKey(entity.Kind)),
                _entities.Values.Count(entity => entity.OwnerPlayerId == player.Id &&
                                                  BuildingDefinitions.All.ContainsKey(entity.Kind))))
                .ToArray()));
        Result = result;
        _resultHistory.Add(result);
        State = MatchState.Finished;
    }

    private MatchConfiguration CreateAdHocResultConfiguration() =>
        new(Width, Height, Seed, MatchMode.HumanVsHuman,
            _players.Values.OrderBy(player => player.Id).Select((player, index) =>
                new MatchPlayerSetup(player.Id, player.Name, true, player.TeamId,
                    index == 0 ? new Vec2(4, 4) : new Vec2(Width - 8, Height - 8))).ToArray());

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
