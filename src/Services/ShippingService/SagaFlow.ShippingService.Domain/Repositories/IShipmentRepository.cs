using SagaFlow.ShippingService.Domain.Entities;

namespace SagaFlow.ShippingService.Domain.Repositories;

/// <summary>
/// Persistence abstraction for the Shipment aggregate.
/// Implemented in the Infrastructure layer — the Domain never depends on EF Core.
/// </summary>
public interface IShipmentRepository
{
    /// <summary>Retrieves a shipment by its primary key. Returns null if not found.</summary>
    Task<Shipment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the shipment for a given order.
    /// Returns null if no shipment has been initiated for the order yet.
    /// </summary>
    Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Persists a new shipment to the store.</summary>
    Task AddAsync(Shipment shipment, CancellationToken cancellationToken = default);

    /// <summary>Flushes all pending EF Core changes to the database in one transaction.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
