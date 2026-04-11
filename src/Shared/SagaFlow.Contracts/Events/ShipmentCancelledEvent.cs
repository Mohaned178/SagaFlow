namespace SagaFlow.Contracts.Events;

public record ShipmentCancelledEvent
{
    public Guid OrderId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
}
