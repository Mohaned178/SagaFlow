namespace SagaFlow.InventoryService.Domain.Exceptions;

/// <summary>
/// Thrown when a product is looked up by ID and does not exist in the database.
/// </summary>
public sealed class ProductNotFoundException : Exception
{
    public Guid ProductId { get; }

    public ProductNotFoundException(Guid productId)
        : base($"Product with ID '{productId}' was not found.")
    {
        ProductId = productId;
    }
}
