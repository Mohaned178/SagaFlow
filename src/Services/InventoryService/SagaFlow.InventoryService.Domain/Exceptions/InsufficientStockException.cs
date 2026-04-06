namespace SagaFlow.InventoryService.Domain.Exceptions;

/// <summary>
/// Thrown by <see cref="Entities.Product.ReserveStock"/> when the requested quantity
/// exceeds current stock. The consumer catches this and publishes InventoryReservationFailedEvent.
/// </summary>
public sealed class InsufficientStockException : Exception
{
    public Guid ProductId { get; }
    public string ProductName { get; }
    public int AvailableQuantity { get; }
    public int RequestedQuantity { get; }

    public InsufficientStockException(
        Guid productId,
        string productName,
        int availableQuantity,
        int requestedQuantity)
        : base($"Insufficient stock for product '{productName}' ({productId}). " +
               $"Requested: {requestedQuantity}, Available: {availableQuantity}.")
    {
        ProductId = productId;
        ProductName = productName;
        AvailableQuantity = availableQuantity;
        RequestedQuantity = requestedQuantity;
    }
}
