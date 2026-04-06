using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Domain.Entities;

/// <summary>
/// Read model representing the customer-visible state of an order.
/// The saga state machine updates this entity as the distributed workflow progresses.
/// </summary>
public sealed class Order
{
    public Guid Id { get; private set; }
    public string CustomerId { get; private set; } = string.Empty;
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal Amount { get; private set; }
    public string ShippingAddress { get; private set; } = string.Empty;
    public OrderState State { get; private set; }
    public string CurrentSagaState { get; private set; } = nameof(OrderState.Pending);
    public string? FailureReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Order() { }

    public static Order Create(
        string customerId,
        Guid productId,
        int quantity,
        decimal amount,
        string shippingAddress)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(shippingAddress);

        return new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId.Trim(),
            ProductId = productId,
            Quantity = quantity,
            Amount = amount,
            ShippingAddress = shippingAddress.Trim(),
            State = OrderState.Pending,
            CurrentSagaState = "Pending",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void SetCurrentSagaState(string currentSagaState)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currentSagaState);

        CurrentSagaState = currentSagaState.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkInventoryReserved()
    {
        State = OrderState.InventoryReserved;
        FailureReason = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkPaymentProcessed()
    {
        State = OrderState.PaymentProcessed;
        FailureReason = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkCompleted()
    {
        State = OrderState.Completed;
        FailureReason = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkCancelled(string? reason)
    {
        State = OrderState.Cancelled;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetFailureReason(string? reason)
    {
        FailureReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = DateTime.UtcNow;
    }
}
