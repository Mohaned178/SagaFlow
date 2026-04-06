namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by ShippingService when shipment creation fails.
/// Consumed by OrderStateMachine to trigger the shipping failure compensation path:
/// refund payment first, then release inventory, then cancel the order.
/// This is the most complex compensation chain (2 steps in strict reverse order).
/// </summary>
public record ShipmentFailedEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
