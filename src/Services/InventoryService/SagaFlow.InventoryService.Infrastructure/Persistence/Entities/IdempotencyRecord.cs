namespace SagaFlow.InventoryService.Infrastructure.Persistence.Entities;

/// <summary>
/// Persisted record of a successfully processed message.
/// Key format: "{OrderId}:{OperationType}" e.g. "550e8400-...:ReserveInventory"
/// Once a key exists, subsequent deliveries of the same message are treated as duplicates.
/// </summary>
public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
