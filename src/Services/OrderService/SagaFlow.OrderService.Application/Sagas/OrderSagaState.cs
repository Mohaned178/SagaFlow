using MassTransit;

namespace SagaFlow.OrderService.Application.Sagas;

public sealed class OrderSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public string? TrackingNumber { get; set; }
    public string? TransactionId { get; set; }
    public bool CancellationRequested { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
