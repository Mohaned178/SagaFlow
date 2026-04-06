namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by InventoryService when stock is insufficient to fulfill an order.
/// Consumed by OrderStateMachine to immediately transition to the Cancelled state
/// (no compensation needed since no stock was actually reserved).
/// </summary>
public record InventoryReservationFailedEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
