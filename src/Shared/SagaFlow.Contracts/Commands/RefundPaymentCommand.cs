namespace SagaFlow.Contracts.Commands;

public record RefundPaymentCommand
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
}
