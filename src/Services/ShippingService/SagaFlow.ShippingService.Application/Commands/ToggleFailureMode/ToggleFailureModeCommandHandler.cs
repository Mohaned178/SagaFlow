using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.ShippingService.Application.Common.Interfaces;

namespace SagaFlow.ShippingService.Application.Commands.ToggleFailureMode;

public sealed class ToggleFailureModeCommandHandler : IRequestHandler<ToggleFailureModeCommand>
{
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<ToggleFailureModeCommandHandler> _logger;

    public ToggleFailureModeCommandHandler(
        IFailureSimulationService failureSimulation,
        ILogger<ToggleFailureModeCommandHandler> logger)
    {
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    public Task Handle(ToggleFailureModeCommand request, CancellationToken cancellationToken)
    {
        _failureSimulation.SetShouldFail(request.ShouldFail);

        _logger.LogInformation(
            "Shipment failure simulation flag set to {ShouldFail}. " +
            "Next CreateShipmentConsumer invocation will {Action}.",
            request.ShouldFail,
            request.ShouldFail
                ? "simulate a FAILURE and publish ShipmentFailedEvent"
                : "create normally and publish ShipmentCreatedEvent");

        return Task.CompletedTask;
    }
}
