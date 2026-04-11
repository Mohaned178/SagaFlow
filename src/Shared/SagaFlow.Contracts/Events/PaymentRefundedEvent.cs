namespace SagaFlow.Contracts.Events;

public record PaymentRefundedEvent
{
    public Guid OrderId { get; init; }
    public string TransactionId { get; init; } = string.Empty;
}
