using System.Collections.ObjectModel;

namespace SettlementRTS.Simulation;

public sealed record BuildingDefinition(
    EntityKind Kind,
    string DisplayName,
    int FootprintWidth,
    int FootprintHeight,
    IReadOnlyDictionary<ResourceType, int> ConstructionCosts,
    double ConstructionDuration,
    double ProductionDuration,
    int WorkerRequirement,
    int Health,
    int TerritoryInfluence,
    Profession WorkerProfession,
    IReadOnlyList<ProductionRecipe> Recipes);

public sealed record ProductionRecipe(
    IReadOnlyDictionary<ResourceType, int> Inputs,
    IReadOnlyDictionary<ResourceType, int> Outputs,
    Profession WorkerProfession,
    ResourceType? RequiredTool,
    EntityKind? RequiredResourceNode,
    int ResourceSearchRadius);

public static class BuildingDefinitions
{
    public static readonly IReadOnlyDictionary<EntityKind, BuildingDefinition> All =
        new ReadOnlyDictionary<EntityKind, BuildingDefinition>(new Dictionary<EntityKind, BuildingDefinition>
        {
            [EntityKind.Headquarters] = Def(EntityKind.Headquarters, "Headquarters", 4, 4, 0, 0, 0, 1000, 10),
            [EntityKind.Residence] = Def(EntityKind.Residence, "Residence", 3, 3, 4, 2, 0, 500, 4),
            [EntityKind.SmallResidence] = Def(EntityKind.SmallResidence, "Small Residence", 2, 2, 3, 1, 0, 350, 3),
            [EntityKind.MediumResidence] = Def(EntityKind.MediumResidence, "Medium Residence", 3, 3, 4, 2, 0, 500, 4),
            [EntityKind.LargeResidence] = Def(EntityKind.LargeResidence, "Large Residence", 4, 4, 7, 3, 0, 700, 5),
            [EntityKind.Woodcutter] = Def(EntityKind.Woodcutter, "Woodcutter", 3, 3, 3, 1, 1, 400, 3, Profession.Woodcutter, outputs: Goods((ResourceType.Logs, 1)), requiredTool: ResourceType.Axe, resourceNode: EntityKind.Tree),
            [EntityKind.Forester] = Def(EntityKind.Forester, "Forester", 3, 3, 3, 1, 1, 400, 3, Profession.Forester),
            [EntityKind.Sawmill] = Def(EntityKind.Sawmill, "Sawmill", 4, 3, 5, 3, 1, 500, 3, Profession.Sawmiller, Goods((ResourceType.Logs, 1)), Goods((ResourceType.Planks, 1))),
            [EntityKind.Stonecutter] = Def(EntityKind.Stonecutter, "Stonecutter", 3, 3, 3, 1, 1, 400, 3, Profession.Stonecutter, outputs: Goods((ResourceType.Stone, 1)), requiredTool: ResourceType.Pickaxe, resourceNode: EntityKind.StoneDeposit),
            [EntityKind.StoneMine] = Def(EntityKind.StoneMine, "Stone Mine", 3, 3, 4, 2, 2, 500, 3, Profession.Miner, Goods((ResourceType.Bread, 1)), Goods((ResourceType.Stone, 1)), ResourceType.Pickaxe, EntityKind.StoneDeposit),
            [EntityKind.Storage] = Def(EntityKind.Storage, "Storage Building", 3, 3, 4, 2, 0, 500, 3),
            [EntityKind.Barracks] = Def(EntityKind.Barracks, "Barracks", 4, 4, 8, 4, 0, 700, 5),
            [EntityKind.GuardTower] = Def(EntityKind.GuardTower, "Guard Tower", 2, 2, 4, 3, 0, 600, 8),
            [EntityKind.SmallTower] = Def(EntityKind.SmallTower, "Small Tower", 2, 2, 4, 3, 0, 600, 8),
            [EntityKind.LargeTower] = Def(EntityKind.LargeTower, "Large Tower", 3, 3, 7, 5, 0, 900, 10),
            [EntityKind.Castle] = Def(EntityKind.Castle, "Castle", 5, 5, 12, 10, 0, 1600, 14),
            [EntityKind.GrainFarm] = Def(EntityKind.GrainFarm, "Grain Farm", 4, 4, 4, 2, 1, 450, 3, Profession.Farmer, outputs: Goods((ResourceType.Grain, 1)), requiredTool: ResourceType.Scythe),
            [EntityKind.Waterworks] = Def(EntityKind.Waterworks, "Waterworks", 3, 3, 3, 2, 1, 400, 3, Profession.WaterCarrier, outputs: Goods((ResourceType.Water, 1))),
            [EntityKind.LivestockFarm] = Def(EntityKind.LivestockFarm, "Livestock Farm", 4, 4, 5, 3, 1, 500, 3, Profession.LivestockFarmer, Goods((ResourceType.Grain, 1), (ResourceType.Water, 1)), Goods((ResourceType.Livestock, 1))),
            [EntityKind.Fisherman] = Def(EntityKind.Fisherman, "Fisherman", 3, 3, 3, 2, 1, 400, 3, Profession.Fisherman, outputs: Goods((ResourceType.Fish, 1)), requiredTool: ResourceType.FishingRod),
            [EntityKind.Mill] = Def(EntityKind.Mill, "Mill", 3, 3, 4, 2, 1, 450, 3, Profession.Miller, Goods((ResourceType.Grain, 1)), Goods((ResourceType.Flour, 1))),
            [EntityKind.Bakery] = Def(EntityKind.Bakery, "Bakery", 3, 3, 4, 3, 1, 450, 3, Profession.Baker, Goods((ResourceType.Flour, 1), (ResourceType.Water, 1)), Goods((ResourceType.Bread, 1))),
            [EntityKind.Slaughterhouse] = Def(EntityKind.Slaughterhouse, "Slaughterhouse", 3, 3, 4, 3, 1, 450, 3, Profession.Butcher, Goods((ResourceType.Livestock, 1)), Goods((ResourceType.Meat, 1))),
            [EntityKind.CoalMine] = Def(EntityKind.CoalMine, "Coal Mine", 3, 3, 5, 4, 2, 550, 3, Profession.Miner, Goods((ResourceType.Bread, 1)), Goods((ResourceType.Coal, 1)), ResourceType.Pickaxe, EntityKind.CoalDeposit),
            [EntityKind.IronMine] = Def(EntityKind.IronMine, "Iron Mine", 3, 3, 5, 4, 2, 550, 3, Profession.Miner, Goods((ResourceType.Meat, 1)), Goods((ResourceType.IronOre, 1)), ResourceType.Pickaxe, EntityKind.IronOreDeposit),
            [EntityKind.GoldMine] = Def(EntityKind.GoldMine, "Gold Mine", 3, 3, 5, 4, 2, 550, 3, Profession.Miner, Goods((ResourceType.Fish, 1)), Goods((ResourceType.GoldOre, 1)), ResourceType.Pickaxe, EntityKind.GoldOreDeposit),
            [EntityKind.IronSmelter] = Def(EntityKind.IronSmelter, "Iron Smelter", 4, 3, 6, 4, 1, 550, 3, Profession.Smelter, Goods((ResourceType.IronOre, 1), (ResourceType.Coal, 1)), Goods((ResourceType.IronBars, 1))),
            [EntityKind.GoldSmelter] = Def(EntityKind.GoldSmelter, "Gold Smelter", 4, 3, 6, 4, 1, 550, 3, Profession.Smelter, Goods((ResourceType.GoldOre, 1), (ResourceType.Coal, 1)), Goods((ResourceType.GoldBars, 1))),
            [EntityKind.ToolSmith] = Def(EntityKind.ToolSmith, "Tool Smith", 4, 3, 6, 4, 1, 550, 3, Profession.Smith, Goods((ResourceType.IronBars, 1), (ResourceType.Coal, 1)), Goods((ResourceType.Tools, 1)), requiredTool: ResourceType.Hammer),
            [EntityKind.WeaponSmith] = Def(EntityKind.WeaponSmith, "Weapon Smith", 4, 3, 6, 4, 1, 550, 3, Profession.Smith, Goods((ResourceType.IronBars, 1), (ResourceType.Coal, 1)), Goods((ResourceType.Swords, 1)), requiredTool: ResourceType.Hammer,
                additionalRecipes: [Recipe(Goods((ResourceType.Planks, 1)), Goods((ResourceType.Bows, 1)), Profession.Smith, ResourceType.Hammer)]),
            [EntityKind.Winery] = Def(EntityKind.Winery, "Winery", 3, 3, 4, 3, 1, 450, 3, Profession.Smith, outputs: Goods((ResourceType.Wine, 1)), requiredTool: ResourceType.Hammer),
            [EntityKind.SmallTemple] = Def(EntityKind.SmallTemple, "Small Temple", 3, 3, 5, 4, 0, 600, 5, outputs: Goods((ResourceType.Mana, 1)), inputs: Goods((ResourceType.Wine, 1))),
            [EntityKind.LargeTemple] = Def(EntityKind.LargeTemple, "Large Temple", 5, 5, 9, 7, 0, 1000, 8),
            [EntityKind.LookoutTower] = Def(EntityKind.LookoutTower, "Lookout Tower", 2, 2, 3, 2, 0, 500, 7),
            [EntityKind.MedicalBuilding] = Def(EntityKind.MedicalBuilding, "Medical Building", 3, 3, 5, 3, 1, 500, 3, Profession.Medic),
            [EntityKind.Market] = Def(EntityKind.Market, "Market", 4, 3, 6, 4, 1, 550, 4, Profession.Carrier),
            [EntityKind.DonkeyFarm] = Def(EntityKind.DonkeyFarm, "Donkey Farm", 4, 4, 5, 3, 1, 500, 3, Profession.LivestockFarmer),
            [EntityKind.VehicleWorkshop] = Def(EntityKind.VehicleWorkshop, "Vehicle Workshop", 5, 4, 8, 6, 1, 650, 3, Profession.Smith),
            [EntityKind.Shipyard] = Def(EntityKind.Shipyard, "Shipyard", 5, 5, 8, 6, 1, 650, 3, Profession.Smith),
        });

    private static IReadOnlyDictionary<ResourceType, int> Goods(params (ResourceType Type, int Amount)[] values) =>
        new ReadOnlyDictionary<ResourceType, int>(
            values.ToDictionary(value => value.Type, value => value.Amount));

    private static BuildingDefinition Def(EntityKind kind, string name, int width, int height,
        int planks, int stone, int workerRequirement, int health, int influence,
        Profession worker = Profession.None,
        IReadOnlyDictionary<ResourceType, int>? inputs = null,
        IReadOnlyDictionary<ResourceType, int>? outputs = null,
        ResourceType? requiredTool = null,
        EntityKind? resourceNode = null,
        IReadOnlyList<ProductionRecipe>? additionalRecipes = null,
        int resourceSearchRadius = 8,
        double productionDuration = 5)
    {
        var costs = new Dictionary<ResourceType, int>();
        if (planks > 0) costs[ResourceType.Planks] = planks;
        if (stone > 0) costs[ResourceType.Stone] = stone;
        var recipes = new List<ProductionRecipe>();
        if (outputs is { Count: > 0 })
            recipes.Add(Recipe(inputs ?? Goods(), outputs, worker, requiredTool, resourceNode, resourceSearchRadius));
        if (additionalRecipes is not null) recipes.AddRange(additionalRecipes);
        return new BuildingDefinition(kind, name, width, height,
            new ReadOnlyDictionary<ResourceType, int>(costs), 10, productionDuration, workerRequirement, health,
            influence, worker, recipes.AsReadOnly());
    }

    private static ProductionRecipe Recipe(IReadOnlyDictionary<ResourceType, int> inputs,
        IReadOnlyDictionary<ResourceType, int> outputs, Profession worker, ResourceType? tool = null,
        EntityKind? resourceNode = null, int resourceSearchRadius = 8) =>
        new(inputs, outputs, worker, tool, resourceNode, resourceSearchRadius);
}
