using SagaFlow.InventoryService.Domain.Exceptions;

namespace SagaFlow.InventoryService.Domain.Entities;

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

        public void ReserveStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (StockQuantity < quantity)
            throw new InsufficientStockException(Id, Name, StockQuantity, quantity);

        StockQuantity -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }

        public void ReleaseStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        StockQuantity += quantity;
        UpdatedAt = DateTime.UtcNow;
    }

        public void SetStock(int newQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newQuantity);

        StockQuantity = newQuantity;
        UpdatedAt = DateTime.UtcNow;
    }
}
