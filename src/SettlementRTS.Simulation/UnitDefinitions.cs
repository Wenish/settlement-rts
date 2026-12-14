using System.Collections.ObjectModel;

namespace SettlementRTS.Simulation;

public sealed record UnitDefinition(
    EntityKind Kind,
    string DisplayName,
    Profession Profession,
    int Health,
    double MovementSpeed,
    int AttackDamage,
    double AttackRange,
    double AttackCooldownSeconds,
    IReadOnlyDictionary<ResourceType, int> RecruitmentCosts);

public static class UnitDefinitions
{
    public static readonly IReadOnlyDictionary<EntityKind, UnitDefinition> All =
        new ReadOnlyDictionary<EntityKind, UnitDefinition>(new Dictionary<EntityKind, UnitDefinition>
    {
        [EntityKind.Settler] = Def(EntityKind.Settler, "Settler", Profession.FreeSettler, 60, 2),
        [EntityKind.Carrier] = Def(EntityKind.Carrier, "Carrier", Profession.Carrier, 70, 2),
        [EntityKind.Builder] = Def(EntityKind.Builder, "Builder", Profession.Builder, 70, 2),
        [EntityKind.Digger] = Def(EntityKind.Digger, "Digger", Profession.Digger, 70, 2),
        [EntityKind.Swordsman] = Def(EntityKind.Swordsman, "Swordsman", Profession.Soldier, 100, 2, 22, 1.5, 0.9, ResourceType.Swords),
        [EntityKind.Archer] = Def(EntityKind.Archer, "Archer", Profession.Soldier, 80, 2.2, 16, 8, 1.2, ResourceType.Bows),
        [EntityKind.Captain] = Def(EntityKind.Captain, "Captain", Profession.Captain, 120, 2, 28, 1.5, 0.9),
        [EntityKind.Medic] = Def(EntityKind.Medic, "Medic", Profession.Medic, 80, 2),
        [EntityKind.Catapult] = Def(EntityKind.Catapult, "Catapult", Profession.CatapultCrew, 160, 1, 50, 10, 3),
        [EntityKind.Pioneer] = Def(EntityKind.Pioneer, "Pioneer", Profession.Pioneer, 80, 2),
        [EntityKind.Geologist] = Def(EntityKind.Geologist, "Geologist", Profession.Geologist, 70, 2),
        [EntityKind.Thief] = Def(EntityKind.Thief, "Thief", Profession.Thief, 60, 2.4),
        [EntityKind.Saboteur] = Def(EntityKind.Saboteur, "Saboteur", Profession.Saboteur, 70, 2),
        [EntityKind.Priest] = Def(EntityKind.Priest, "Priest", Profession.Priest, 70, 2),
    });

    private static UnitDefinition Def(EntityKind kind, string name, Profession profession, int health, double speed,
        int damage = 0, double range = 0, double cooldown = 0, ResourceType? weapon = null)
    {
        var costs = weapon is { } resource
            ? new Dictionary<ResourceType, int> { [resource] = 1 }
            : new Dictionary<ResourceType, int>();
        return new UnitDefinition(kind, name, profession, health, speed, damage, range, cooldown,
            new ReadOnlyDictionary<ResourceType, int>(costs));
    }
}
