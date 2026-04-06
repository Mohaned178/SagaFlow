using Microsoft.EntityFrameworkCore;
using SagaFlow.InventoryService.Application.Common.Interfaces;
using SagaFlow.InventoryService.Infrastructure.Persistence;
using SagaFlow.InventoryService.Infrastructure.Persistence.Entities;

namespace SagaFlow.InventoryService.Infrastructure.Persistence.Repositories;

public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly InventoryDbContext _context;

    public IdempotencyRepository(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => await _context.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(r => r.Key == key, cancellationToken);

    /// <summary>
    /// Adds the idempotency record to the EF change tracker WITHOUT calling SaveChanges.
    /// The record is committed atomically with the business entity changes
    /// when the command handler calls IProductRepository.SaveChangesAsync().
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
