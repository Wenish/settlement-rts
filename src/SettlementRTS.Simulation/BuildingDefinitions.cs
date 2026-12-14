namespace SettlementRTS.Simulation;

public sealed record BuildingDefinition(
    EntityKind Kind,
    string DisplayName,
    int FootprintWidth,
    int FootprintHeight,
    IReadOnlyDictionary<ResourceType, int> ConstructionCosts,
    double ConstructionDuration,
    int WorkerRequirement,
    int Health,
    int TerritoryInfluence);

public static class BuildingDefinitions
{
    public static readonly IReadOnlyDictionary<EntityKind, BuildingDefinition> All =
        new Dictionary<EntityKind, BuildingDefinition>
        {
            [EntityKind.Headquarters] = Def(EntityKind.Headquarters, "Headquarters", 4, 4, 0, 0, 6, 1000, 10),
            [EntityKind.Residence] = Def(EntityKind.Residence, "Residence", 3, 3, 4, 2, 1, 500, 4),
            [EntityKind.Woodcutter] = Def(EntityKind.Woodcutter, "Woodcutter", 3, 3, 3, 1, 1, 400, 3),
            [EntityKind.Sawmill] = Def(EntityKind.Sawmill, "Sawmill", 4, 3, 5, 3, 1, 500, 3),
            [EntityKind.Stonecutter] = Def(EntityKind.Stonecutter, "Stonecutter", 3, 3, 3, 1, 1, 400, 3),
            [EntityKind.Storage] = Def(EntityKind.Storage, "Storage Building", 3, 3, 4, 2, 0, 500, 3),
            [EntityKind.Barracks] = Def(EntityKind.Barracks, "Barracks", 4, 4, 8, 4, 1, 700, 5),
            [EntityKind.GuardTower] = Def(EntityKind.GuardTower, "Guard Tower", 2, 2, 4, 3, 0, 600, 8),
        };

    private static BuildingDefinition Def(EntityKind kind, string name, int width, int height,
        int planks, int stone, int workerRequirement, int health, int influence)
    {
        var costs = new Dictionary<ResourceType, int>();
        if (planks > 0) costs[ResourceType.Planks] = planks;
        if (stone > 0) costs[ResourceType.Stone] = stone;
        return new BuildingDefinition(kind, name, width, height, costs, 10,
            workerRequirement, health, influence);
    }
}
