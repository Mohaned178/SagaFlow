namespace SagaFlow.InventoryService.Infrastructure.Persistence.Entities;

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
