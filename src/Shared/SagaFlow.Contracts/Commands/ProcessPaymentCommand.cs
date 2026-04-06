namespace SagaFlow.Contracts.Commands;

public record ProcessPaymentCommand
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public string CustomerId { get; init; } = string.Empty;
}
