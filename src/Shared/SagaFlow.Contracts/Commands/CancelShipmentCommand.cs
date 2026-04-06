namespace SagaFlow.Contracts.Commands;

/// <summary>
/// Compensating command. Cancels a shipment that was created by <see cref="CreateShipmentCommand"/>.
/// Reserved for future Saga paths where a completed shipment must be reversed.
/// </summary>
public record CancelShipmentCommand
{
    public Guid OrderId { get; init; }
}
