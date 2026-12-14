namespace SettlementRTS.Simulation;

public readonly record struct Vec2(double X, double Y)
{
    public static Vec2 Zero => new(0, 0);
    public double LengthSquaredTo(Vec2 other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return dx * dx + dy * dy;
    }

    public Vec2 Normalized()
    {
        var length = Math.Sqrt(X * X + Y * Y);
        return length <= double.Epsilon ? Zero : new Vec2(X / length, Y / length);
    }

    public static Vec2 operator +(Vec2 left, Vec2 right) => new(left.X + right.X, left.Y + right.Y);
    public static Vec2 operator -(Vec2 left, Vec2 right) => new(left.X - right.X, left.Y - right.Y);
    public static Vec2 operator *(Vec2 value, double multiplier) => new(value.X * multiplier, value.Y * multiplier);
}

public enum EntityKind
{
    Settler,
    Carrier,
    Builder,
    Swordsman,
    Archer,
    Headquarters,
    Residence,
    Woodcutter,
    Sawmill,
    Stonecutter,
    Storage,
    Barracks,
    GuardTower,
    ConstructionSite,
    Tree,
    StoneDeposit,
    Digger,
    Forester,
    StoneMine,
    GrainFarm,
    Waterworks,
    LivestockFarm,
    Fisherman,
    Mill,
    Bakery,
    Slaughterhouse,
    CoalMine,
    IronMine,
    GoldMine,
    IronSmelter,
    GoldSmelter,
    ToolSmith,
    WeaponSmith,
    SmallTower,
    LargeTower,
    Castle,
    Winery,
    SmallTemple,
    LargeTemple,
    LookoutTower,
    MedicalBuilding,
    Market,
    DonkeyFarm,
    VehicleWorkshop,
    Shipyard,
    SmallResidence,
    MediumResidence,
    LargeResidence,
    Captain,
    Medic,
    Catapult,
    Pioneer,
    Geologist,
    Thief,
    Saboteur,
    Priest,
    CoalDeposit,
    IronOreDeposit,
    GoldOreDeposit
}

public enum ResourceType
{
    Logs,
    Planks,
    Stone,
    Swords,
    Bows,
    Grain,
    Water,
    Livestock,
    Flour,
    Bread,
    Meat,
    Fish,
    Coal,
    IronOre,
    GoldOre,
    IronBars,
    GoldBars,
    Wine,
    Mana,
    Axe,
    Pickaxe,
    Scythe,
    FishingRod,
    Hammer,
    Shovel,
    MilitaryEquipment,
    Tools,
}

public enum Profession
{
    None,
    FreeSettler,
    Carrier,
    Digger,
    Builder,
    Woodcutter,
    Forester,
    Stonecutter,
    Sawmiller,
    Miner,
    Farmer,
    WaterCarrier,
    LivestockFarmer,
    Fisherman,
    Miller,
    Baker,
    Butcher,
    Smelter,
    Smith,
    Soldier,
    Captain,
    Medic,
    CatapultCrew,
    Pioneer,
    Geologist,
    Thief,
    Saboteur,
    Priest,
}

public enum MatchState
{
    Configuring,
    Running,
    Finished
}

public enum MatchMode
{
    HumanVsHuman,
    HumanVsAi,
    AiVsAi
}

public sealed record MatchPlayerSetup(int Id, string Name, bool IsHuman, int TeamId, Vec2 StartingPosition);

public sealed record MatchConfiguration(
    int Width,
    int Height,
    int Seed,
    MatchMode Type,
    IReadOnlyList<MatchPlayerSetup> Players,
    int AiDecisionIntervalTicks = 40);

public sealed record MatchPlayerResult(int PlayerId, bool IsDefeated, int RemainingUnits, int RemainingBuildings);

public sealed record MatchResult(
    MatchConfiguration Configuration,
    int FinalTick,
    int? WinningTeamId,
    IReadOnlyList<int> WinningPlayerIds,
    IReadOnlyList<MatchPlayerResult> Players)
{
    public GameSimulation Replay() => MatchFactory.Create(Configuration);
}

public enum TransportJobState
{
    Pending,
    Reserved,
    MovingToSource,
    PickingUp,
    MovingToDestination,
    Delivering,
    Completed,
    Cancelled
}

public sealed class Inventory
{
    private readonly Dictionary<ResourceType, int> _amounts = new();
    private readonly Dictionary<(int JobId, ResourceType Resource), int> _outgoingReservations = new();
    private readonly Dictionary<(int JobId, ResourceType Resource), int> _incomingReservations = new();

    public IReadOnlyDictionary<ResourceType, int> Amounts => _amounts;

    public int Get(ResourceType type) => _amounts.GetValueOrDefault(type);
    public int GetAvailable(ResourceType type) =>
        Math.Max(0, Get(type) - _outgoingReservations.Where(pair => pair.Key.Resource == type).Sum(pair => pair.Value));
    public int GetReservedIncoming(ResourceType type) =>
        _incomingReservations.Where(pair => pair.Key.Resource == type).Sum(pair => pair.Value);

    public bool Add(ResourceType type, int amount)
    {
        if (amount < 0) return false;
        _amounts[type] = Get(type) + amount;
        return true;
    }

    public bool TryRemove(ResourceType type, int amount)
    {
        if (amount < 0 || GetAvailable(type) < amount) return false;
        _amounts[type] = Get(type) - amount;
        return true;
    }

    internal bool TryReserveOutgoing(int jobId, ResourceType type, int amount)
    {
        if (amount <= 0 || GetAvailable(type) < amount) return false;
        _outgoingReservations[(jobId, type)] = amount;
        return true;
    }

    internal bool TryReserveIncoming(int jobId, ResourceType type, int amount)
    {
        if (amount <= 0 || _incomingReservations.ContainsKey((jobId, type))) return false;
        _incomingReservations[(jobId, type)] = amount;
        return true;
    }

    internal bool ConsumeOutgoingReservation(int jobId, ResourceType type, int amount)
    {
        if (!_outgoingReservations.TryGetValue((jobId, type), out var reserved) ||
            reserved != amount || Get(type) < amount) return false;
        _outgoingReservations.Remove((jobId, type));
        _amounts[type] = Get(type) - amount;
        return true;
    }

    internal bool ConsumeIncomingReservation(int jobId, ResourceType type, int amount)
    {
        if (!_incomingReservations.TryGetValue((jobId, type), out var reserved) || reserved != amount)
            return false;
        _incomingReservations.Remove((jobId, type));
        return Add(type, amount);
    }

    internal void ReleaseReservations(int jobId)
    {
        foreach (var key in _outgoingReservations.Keys.Where(key => key.JobId == jobId).ToArray())
            _outgoingReservations.Remove(key);
        foreach (var key in _incomingReservations.Keys.Where(key => key.JobId == jobId).ToArray())
            _incomingReservations.Remove(key);
    }
}

public sealed class Entity
{
    private readonly HashSet<int> _assignedWorkerIds = new();
    private readonly List<Vec2> _path = new();
    public int Id { get; init; }
    public EntityKind Kind { get; init; }
    public int OwnerPlayerId { get; set; }
    public Profession Profession { get; internal set; }
    public Vec2 Position { get; set; }
    public int Health { get; set; } = 100;
    public int MaxHealth { get; set; } = 100;
    public Vec2? MoveTarget { get; set; }
    public IReadOnlyList<Vec2> Path => _path;
    internal int PathIndex { get; set; }
    internal int PathRequestVersion { get; set; }
    internal bool PathRequestPending { get; set; }
    internal Vec2? PathRequestedDestination { get; set; }
    public int? AttackTargetId { get; set; }
    public bool IsAttackMoving { get; internal set; }
    public Vec2? AttackMoveDestination { get; internal set; }
    public Inventory Inventory { get; } = new();
    public int? AssignedWorkerId { get; internal set; }
    public IReadOnlyCollection<int> AssignedWorkerIds => _assignedWorkerIds;
    public double ProductionProgress { get; set; }
    public double ConstructionProgress { get; set; }
    public EntityKind? ConstructionKind { get; set; }
    public double AttackCooldown { get; set; }
    public Dictionary<ResourceType, int> ConstructionRemaining { get; } = new();
    public string? CurrentTask { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int ConstructionPriority { get; set; } = 100;
    public int ProductionPriority { get; set; } = 100;

    internal bool AddAssignedWorker(int workerId) => _assignedWorkerIds.Add(workerId);
    internal void RemoveAssignedWorker(int workerId) => _assignedWorkerIds.Remove(workerId);
    internal void ClearAssignedWorkers() => _assignedWorkerIds.Clear();
    internal void SetPath(IEnumerable<Vec2> path)
    {
        _path.Clear();
        _path.AddRange(path);
        PathIndex = 0;
    }
}

public sealed class Player
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public bool IsHuman { get; init; }
    public bool IsDefeated { get; set; }
    public int TeamId { get; init; }
    public Inventory Inventory { get; } = new();
    public int PopulationCount { get; internal set; }
    public int FreePopulationCount { get; internal set; }
    private readonly Dictionary<Profession, int> _professionPopulation = new();
    public IReadOnlyDictionary<Profession, int> ProfessionPopulation => _professionPopulation;

    internal void ChangePopulation(Profession profession, int delta)
    {
        PopulationCount += delta;
        if (profession == Profession.FreeSettler) FreePopulationCount += delta;
        if (profession != Profession.None)
            _professionPopulation[profession] = _professionPopulation.GetValueOrDefault(profession) + delta;
    }

    internal void ChangeProfession(Profession oldProfession, Profession newProfession)
    {
        if (oldProfession == newProfession) return;
        if (oldProfession == Profession.FreeSettler) FreePopulationCount--;
        if (oldProfession != Profession.None)
            _professionPopulation[oldProfession] = _professionPopulation.GetValueOrDefault(oldProfession) - 1;
        if (newProfession == Profession.FreeSettler) FreePopulationCount++;
        if (newProfession != Profession.None)
            _professionPopulation[newProfession] = _professionPopulation.GetValueOrDefault(newProfession) + 1;
    }
}

public sealed class Team
{
    public int Id { get; init; }
    public IReadOnlyCollection<int> PlayerIds => _playerIds.Order().ToArray();
    private readonly HashSet<int> _playerIds = new();
    internal void AddPlayer(int playerId) => _playerIds.Add(playerId);
    internal void RemovePlayer(int playerId) => _playerIds.Remove(playerId);
}
