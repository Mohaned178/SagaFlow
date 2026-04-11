namespace SagaFlow.Contracts.Events;

public record ShipmentFailedEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
