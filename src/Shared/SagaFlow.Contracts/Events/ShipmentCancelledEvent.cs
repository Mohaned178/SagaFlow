namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by ShippingService after successfully cancelling a created shipment
/// during saga compensation.
/// </summary>
public record ShipmentCancelledEvent
{
    public Guid OrderId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
}
