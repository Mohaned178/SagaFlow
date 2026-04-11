namespace SagaFlow.Contracts.Events;

public record PaymentProcessedEvent
{
    public Guid OrderId { get; init; }
    public string TransactionId { get; init; } = string.Empty;
}
