namespace SettlementRTS.Simulation;

public interface IGameCommand
{
    int PlayerId { get; }
}

public sealed record PlaceBuildingCommand(int PlayerId, EntityKind BuildingKind, Vec2 Position) : IGameCommand;
public sealed record CancelConstructionCommand(int PlayerId, int ConstructionSiteId) : IGameCommand;
public sealed record DemolishBuildingCommand(int PlayerId, int BuildingId) : IGameCommand;
public sealed record MoveUnitsCommand(int PlayerId, int[] UnitIds, Vec2 Destination) : IGameCommand;
public sealed record AttackTargetCommand(int PlayerId, int[] UnitIds, int TargetId) : IGameCommand;
public sealed record AttackMoveCommand(int PlayerId, int[] UnitIds, Vec2 Destination) : IGameCommand;
public sealed record StopUnitsCommand(int PlayerId, int[] UnitIds) : IGameCommand;
public sealed record RecruitUnitCommand(int PlayerId, int BarracksId, EntityKind UnitKind) : IGameCommand;
public sealed record SetBuildingEnabledCommand(int PlayerId, int BuildingId, bool Enabled) : IGameCommand;
public sealed record SetConstructionPriorityCommand(int PlayerId, int ConstructionSiteId, int Priority) : IGameCommand;
public sealed record SetWorkforceAssignmentCommand(int PlayerId, int BuildingId, int? WorkerId) : IGameCommand;
public sealed record SetProductionPriorityCommand(int PlayerId, int BuildingId, int Priority) : IGameCommand;
public sealed record CreateTransportJobCommand(
    int PlayerId,
    ResourceType ResourceType,
    int Amount,
    int SourceEntityId,
    int DestinationEntityId) : IGameCommand;
