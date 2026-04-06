using Microsoft.EntityFrameworkCore;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Infrastructure.Persistence;
using SagaFlow.PaymentService.Infrastructure.Persistence.Entities;

namespace SagaFlow.PaymentService.Infrastructure.Persistence.Repositories;

public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly PaymentDbContext _context;

    public IdempotencyRepository(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => await _context.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(r => r.Key == key, cancellationToken);

    /// <summary>
    /// Adds the idempotency record to the EF change tracker WITHOUT calling SaveChanges.
    /// The record is committed atomically with the payment entity changes
    /// when the command handler calls IPaymentRepository.SaveChangesAsync().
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
