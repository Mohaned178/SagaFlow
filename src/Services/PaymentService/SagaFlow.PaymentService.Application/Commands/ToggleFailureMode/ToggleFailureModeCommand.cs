using MediatR;

namespace SagaFlow.PaymentService.Application.Commands.ToggleFailureMode;

public record ToggleFailureModeCommand(bool ShouldFail) : IRequest;
