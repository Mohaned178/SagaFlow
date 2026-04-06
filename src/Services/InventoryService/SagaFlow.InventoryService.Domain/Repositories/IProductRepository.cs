using SagaFlow.InventoryService.Domain.Entities;

namespace SagaFlow.InventoryService.Domain.Repositories;

/// <summary>
/// Repository abstraction for Product persistence.
/// Defined in the Domain layer so Application and Infrastructure depend on it,
/// not the other way around (Dependency Inversion Principle).
/// SaveChangesAsync is explicit here to give command handlers full control over transaction boundaries.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists all pending changes (product mutations + staged idempotency records)
    /// in a single database transaction.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
