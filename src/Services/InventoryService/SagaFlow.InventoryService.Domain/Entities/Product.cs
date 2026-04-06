using SagaFlow.InventoryService.Domain.Exceptions;

namespace SagaFlow.InventoryService.Domain.Entities;

/// <summary>
/// Aggregate root representing a product in the inventory.
/// All stock mutations go through domain methods to enforce invariants.
/// </summary>
public sealed class Product
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Product() { }

    public static Product Create(string name, decimal price, int initialStock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegative(initialStock);

        return new Product
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Price = price,
            StockQuantity = initialStock,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Deducts stock for an order reservation.
    /// Throws <see cref="InsufficientStockException"/> if not enough stock is available.
    /// </summary>
    public void ReserveStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (StockQuantity < quantity)
            throw new InsufficientStockException(Id, Name, StockQuantity, quantity);

        StockQuantity -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Restores previously reserved stock. Called as a compensating action.
    /// </summary>
    public void ReleaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        StockQuantity += quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Overrides the absolute stock level. Manual admin operation only — never used by the Saga.
    /// </summary>
    public void SetStock(int newQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newQuantity);

        StockQuantity = newQuantity;
        UpdatedAt = DateTime.UtcNow;
    }
}
