namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by PaymentService after successfully refunding a processed payment
/// during saga compensation.
/// </summary>
public record PaymentRefundedEvent
{
    public Guid OrderId { get; init; }
    public string TransactionId { get; init; } = string.Empty;
}
