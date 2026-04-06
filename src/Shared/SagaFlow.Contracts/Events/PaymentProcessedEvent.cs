namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by PaymentService after successfully processing a payment.
/// </summary>
public record PaymentProcessedEvent
{
    public Guid OrderId { get; init; }
    public string TransactionId { get; init; } = string.Empty;
}
