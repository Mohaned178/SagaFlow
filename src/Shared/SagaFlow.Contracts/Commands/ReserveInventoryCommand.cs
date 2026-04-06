namespace SagaFlow.Contracts.Commands;

public record ReserveInventoryCommand
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
