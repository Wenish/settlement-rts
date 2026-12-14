namespace SettlementRTS.Simulation;

public sealed class TransportJob
{
    public int Id { get; init; }
    public ResourceType ResourceType { get; init; }
    public int Amount { get; init; }
    public int SourceEntityId { get; set; }
    public int DestinationEntityId { get; set; }
    public int OwnerPlayerId { get; init; }
    public int? CarrierEntityId { get; set; }
    public int Priority { get; init; }
    public TransportJobState State { get; set; } = TransportJobState.Pending;
}
