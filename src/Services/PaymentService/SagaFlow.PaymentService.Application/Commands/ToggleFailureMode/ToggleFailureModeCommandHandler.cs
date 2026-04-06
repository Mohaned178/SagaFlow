using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.PaymentService.Application.Common.Interfaces;

namespace SagaFlow.PaymentService.Application.Commands.ToggleFailureMode;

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
            "Payment failure simulation flag set to {ShouldFail}. " +
            "Next ProcessPaymentConsumer invocation will {Action}.",
            request.ShouldFail,
            request.ShouldFail ? "simulate a FAILURE and publish PaymentFailedEvent" : "process normally and publish PaymentProcessedEvent");

        return Task.CompletedTask;
    }
}
