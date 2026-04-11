namespace SagaFlow.Contracts.Events;

public record OrderPlacedEvent
{
    public Guid OrderId { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
    public decimal Amount { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
}
