namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by InventoryService after successfully reserving stock for an order.
/// Consumed by OrderStateMachine to advance to the ProcessingPayment state.
/// </summary>
public record InventoryReservedEvent
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
