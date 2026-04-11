namespace SagaFlow.Contracts.Events;

public record InventoryReleasedEvent
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
