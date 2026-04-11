using SagaFlow.PaymentService.Domain.Enums;

namespace SagaFlow.PaymentService.Domain.Entities;

public sealed class Payment
{
    public Guid Id { get; private set; }

        public Guid OrderId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

        public string? TransactionId { get; private set; }

    public string CustomerId { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Payment() { }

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

        public void MarkFailed()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                $"Cannot fail payment {Id}: current status is {Status}. Only Pending payments can be failed.");

        Status = PaymentStatus.Failed;
        UpdatedAt = DateTime.UtcNow;
    }

        public void MarkRefunded()
    {
        if (Status != PaymentStatus.Processed)
            throw new InvalidOperationException(
                $"Cannot refund payment {Id}: current status is {Status}. Only Processed payments can be refunded.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;
    }
}
