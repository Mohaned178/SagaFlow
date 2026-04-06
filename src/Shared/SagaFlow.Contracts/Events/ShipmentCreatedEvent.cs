namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by ShippingService after successfully creating a shipment.
/// Consumed by OrderStateMachine to transition the Saga to the final Completed state.
/// </summary>
public record ShipmentCreatedEvent
{
    public Guid OrderId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
}
