namespace SagaFlow.Contracts.Commands;

public record CreateShipmentCommand
{
    public Guid OrderId { get; init; }
    public string CustomerId { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
}
