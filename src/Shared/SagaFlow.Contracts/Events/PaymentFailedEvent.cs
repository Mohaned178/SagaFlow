namespace SagaFlow.Contracts.Events;

/// <summary>
/// Published by PaymentService when payment processing fails.
/// Consumed by OrderStateMachine to trigger the payment failure compensation path:
/// release reserved inventory, then cancel the order.
/// </summary>
public record PaymentFailedEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
