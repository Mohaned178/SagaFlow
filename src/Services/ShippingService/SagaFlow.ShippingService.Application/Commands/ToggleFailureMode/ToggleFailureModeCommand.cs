using MediatR;

namespace SagaFlow.ShippingService.Application.Commands.ToggleFailureMode;

/// <summary>
/// Toggles the shipment failure simulation flag.
/// When ShouldFail = true, CreateShipmentConsumer will publish ShipmentFailedEvent instead of creating a shipment.
/// </summary>
public record ToggleFailureModeCommand(bool ShouldFail) : IRequest;
