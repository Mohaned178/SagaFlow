using MediatR;

namespace SagaFlow.PaymentService.Application.Commands.ToggleFailureMode;

/// <summary>
/// Toggles the payment failure simulation flag.
/// When ShouldFail = true, ProcessPaymentConsumer will publish PaymentFailedEvent instead of processing.
/// </summary>
public record ToggleFailureModeCommand(bool ShouldFail) : IRequest;
