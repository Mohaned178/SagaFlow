namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by InventoryService after successfully releasing previously reserved stock
/// during saga compensation.
/// </summary>
public record InventoryReleasedEvent
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
