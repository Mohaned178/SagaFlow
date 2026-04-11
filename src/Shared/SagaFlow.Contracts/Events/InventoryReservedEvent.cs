namespace SagaFlow.Contracts.Events;

public record InventoryReservedEvent
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
