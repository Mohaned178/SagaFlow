using SagaFlow.PaymentService.Domain.Entities;

namespace SagaFlow.PaymentService.Domain.Repositories;

/// <summary>
/// Persistence abstraction for the Payment aggregate.
/// Implemented in the Infrastructure layer — the Domain never depends on EF Core.
/// </summary>
public interface IPaymentRepository
{
    /// <summary>Retrieves a payment by its primary key. Returns null if not found.</summary>
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the payment for a given order.
    /// Returns null if no payment has been initiated for the order yet.
    /// </summary>
    Task<Payment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Persists a new payment to the store.</summary>
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);

    /// <summary>Flushes all pending EF Core changes to the database in one transaction.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
