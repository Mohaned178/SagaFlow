namespace SagaFlow.InventoryService.Application.Common.Interfaces;

public interface IIdempotencyRepository
{
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

        Task StageAsync(string key, CancellationToken cancellationToken = default);
}
