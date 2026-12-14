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
    StoneDeposit
}

public enum ResourceType
{
    Logs,
    Planks,
    Stone,
    Swords,
    Bows,
}

public enum MatchState
{
    Configuring,
    Running,
    Finished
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

    public IReadOnlyDictionary<ResourceType, int> Amounts => _amounts;

    public int Get(ResourceType type) => _amounts.GetValueOrDefault(type);

    public bool Add(ResourceType type, int amount)
    {
        if (amount < 0) return false;
        _amounts[type] = Get(type) + amount;
        return true;
    }

    public bool TryRemove(ResourceType type, int amount)
    {
        if (amount < 0 || Get(type) < amount) return false;
        _amounts[type] = Get(type) - amount;
        return true;
    }
}

public sealed class Entity
{
    public int Id { get; init; }
    public EntityKind Kind { get; init; }
    public int OwnerPlayerId { get; set; }
    public Vec2 Position { get; set; }
    public int Health { get; set; } = 100;
    public int MaxHealth { get; set; } = 100;
    public Vec2? MoveTarget { get; set; }
    public int? AttackTargetId { get; set; }
    public Inventory Inventory { get; } = new();
    public int? AssignedWorkerId { get; set; }
    public double ProductionProgress { get; set; }
    public double ConstructionProgress { get; set; }
    public EntityKind? ConstructionKind { get; set; }
    public double AttackCooldown { get; set; }
    public Dictionary<ResourceType, int> ConstructionRemaining { get; } = new();
    public string? CurrentTask { get; set; }
}

public sealed class Player
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public bool IsHuman { get; init; }
    public bool IsDefeated { get; set; }
}
