namespace SagaFlow.PaymentService.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a payment within the SagaFlow system.
/// Transitions: Pending → Processed | Failed → Refunded
/// </summary>
public enum PaymentStatus
{
    /// <summary>Payment record created but not yet processed.</summary>
    Pending = 0,

    /// <summary>Payment was successfully processed. TransactionId is set.</summary>
    Processed = 1,

    /// <summary>Payment processing failed (e.g., insufficient funds, failure simulation).</summary>
    Failed = 2,

    /// <summary>Payment was refunded as part of a Saga compensation step.</summary>
    Refunded = 3
}
