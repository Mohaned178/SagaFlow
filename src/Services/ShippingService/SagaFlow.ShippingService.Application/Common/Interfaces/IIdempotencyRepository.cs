namespace SagaFlow.ShippingService.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the idempotency table so Application layer consumers
/// stay free of EF Core / SQL dependencies.
///
/// Idempotency design:
///   - <see cref="ExistsAsync"/> is a read-only check (AS NO TRACKING).
///   - <see cref="StageAsync"/> adds the record to the EF Core change tracker WITHOUT saving.
///     The actual INSERT happens when the command handler calls IShipmentRepository.SaveChangesAsync(),
///     making the shipment mutation and idempotency record a single atomic transaction.
/// </summary>
public interface IIdempotencyRepository
{
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages (but does not save) an idempotency record with the given key.
    /// Must be followed by SaveChangesAsync on the shared DbContext.
    /// </summary>
    Task StageAsync(string key, CancellationToken cancellationToken = default);
}
