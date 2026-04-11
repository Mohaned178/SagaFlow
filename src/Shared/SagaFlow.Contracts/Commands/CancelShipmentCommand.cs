namespace SagaFlow.Contracts.Commands;

public record CancelShipmentCommand
{
    public Guid OrderId { get; init; }
}
