namespace SagaFlow.Contracts.Commands;

/// <summary>
/// Compensating command. Restores stock that was previously reserved by <see cref="ReserveInventoryCommand"/>.
/// Sent by the OrderStateMachine when payment or shipping fails.
/// </summary>
public record ReleaseInventoryCommand
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
