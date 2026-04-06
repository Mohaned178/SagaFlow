using SagaFlow.PaymentService.Domain.Enums;

namespace SagaFlow.PaymentService.Domain.Entities;

/// <summary>
/// Aggregate root representing a payment attempt within the SagaFlow order saga.
/// All state transitions go through domain methods to maintain invariants.
/// </summary>
public sealed class Payment
{
    public Guid Id { get; private set; }

    /// <summary>The order this payment is associated with. Globally unique per saga instance.</summary>
    public Guid OrderId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    /// <summary>
    /// Set when a payment is successfully processed.
    /// Null for Pending, Failed, or Refunded payments.
    /// </summary>
    public string? TransactionId { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Payment() { }

    /// <summary>
    /// Creates a new payment in the Pending state.
    /// </summary>
    public static Payment Create(Guid orderId, decimal amount, string customerId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        return new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Amount = amount,
            CustomerId = customerId.Trim(),
            Status = PaymentStatus.Pending,
            TransactionId = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Marks the payment as successfully processed with the given transaction ID.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the payment is not in Pending state.</exception>
    public void MarkProcessed(string transactionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transactionId);

        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot process payment {Id}: current status is {Status}. Only Pending payments can be processed.");

        TransactionId = transactionId;
        Status = PaymentStatus.Processed;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the payment as failed with an optional reason.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the payment is not in Pending state.</exception>
    public void MarkFailed()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot fail payment {Id}: current status is {Status}. Only Pending payments can be failed.");

        Status = PaymentStatus.Failed;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the payment as refunded. Called by the Saga compensation path.
    /// Only Processed payments can be refunded.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the payment has not been processed.</exception>
    public void MarkRefunded()
    {
        if (Status != PaymentStatus.Processed)
            throw new InvalidOperationException(
                $"Cannot refund payment {Id}: current status is {Status}. Only Processed payments can be refunded.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;
    }
}
