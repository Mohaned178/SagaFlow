namespace SagaFlow.Contracts.Events;

/// <summary>
/// Trigger event that starts a new Saga instance.
/// Published by OrderService when a new order is created via POST /api/orders.
/// </summary>
public record OrderPlacedEvent
{
    public Guid OrderId { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal Amount { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
}
