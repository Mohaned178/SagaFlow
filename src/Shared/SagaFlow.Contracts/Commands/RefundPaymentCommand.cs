namespace SagaFlow.Contracts.Commands;

/// <summary>
/// Compensating command. Reverses a payment that was processed by <see cref="ProcessPaymentCommand"/>.
/// Sent by the OrderStateMachine when shipping fails.
/// </summary>
public record RefundPaymentCommand
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
}
