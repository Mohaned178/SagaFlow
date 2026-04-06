namespace SagaFlow.OrderService.Domain.Entities;

/// <summary>
/// Immutable audit trail row for a saga event or transition.
/// </summary>
public sealed class OrderHistory
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string Event { get; private set; } = string.Empty;
    public string FromState { get; private set; } = string.Empty;
    public string ToState { get; private set; } = string.Empty;
    public bool IsSuccess { get; private set; }
    public string? Details { get; private set; }
    public DateTime Timestamp { get; private set; }

    private OrderHistory() { }

    public static OrderHistory Create(
        Guid orderId,
        string @event,
        string fromState,
        string toState,
        bool isSuccess,
        string? details = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(@event);
        ArgumentException.ThrowIfNullOrWhiteSpace(fromState);
        ArgumentException.ThrowIfNullOrWhiteSpace(toState);

        return new OrderHistory
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            Event = @event.Trim(),
            FromState = fromState.Trim(),
            ToState = toState.Trim(),
            IsSuccess = isSuccess,
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim(),
            Timestamp = DateTime.UtcNow
        };
    }
}
