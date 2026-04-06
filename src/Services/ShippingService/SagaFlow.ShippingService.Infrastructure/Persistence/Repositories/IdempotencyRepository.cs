using Microsoft.EntityFrameworkCore;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Infrastructure.Persistence;
using SagaFlow.ShippingService.Infrastructure.Persistence.Entities;

namespace SagaFlow.ShippingService.Infrastructure.Persistence.Repositories;

public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly ShippingDbContext _context;

    public IdempotencyRepository(ShippingDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => await _context.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(r => r.Key == key, cancellationToken);

    /// <summary>
    /// Adds the idempotency record to the EF change tracker WITHOUT calling SaveChanges.
    /// The record is committed atomically with the shipment entity changes
    /// when the consumer calls IShipmentRepository.SaveChangesAsync().
    /// </summary>
    public Task StageAsync(string key, CancellationToken cancellationToken = default)
    {
        _context.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            Key = key,
            ProcessedAt = DateTime.UtcNow
        });

        return Task.CompletedTask;
    }
}
