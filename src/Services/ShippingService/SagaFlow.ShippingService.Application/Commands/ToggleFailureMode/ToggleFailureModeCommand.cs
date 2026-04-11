using MediatR;

namespace SagaFlow.ShippingService.Application.Commands.ToggleFailureMode;

public record ToggleFailureModeCommand(bool ShouldFail) : IRequest;
