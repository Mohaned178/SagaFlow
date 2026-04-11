namespace SagaFlow.Contracts.Events;

public record ShipmentCreatedEvent
{
    public Guid OrderId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
}
