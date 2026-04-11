using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.PaymentService.API.Models.Requests;
using SagaFlow.PaymentService.API.Models.Responses;
using SagaFlow.PaymentService.Application.Commands.ToggleFailureMode;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Application.DTOs;
using SagaFlow.PaymentService.Application.Queries.GetPaymentByOrderId;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.PaymentService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IMediator mediator,
        IFailureSimulationService failureSimulation,
        ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

        [HttpGet("{orderId:guid}")]
    [SwaggerOperation(
        Summary = "Get payment by order ID",
        OperationId = "GetPaymentByOrderId",
        Tags = ["Payments"])]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var payment = await _mediator.Send(new GetPaymentByOrderIdQuery(orderId), cancellationToken);

        return payment is null
            ? NotFound(new ProblemDetails
            {
                Title = "Payment not found",
                Detail = $"No payment found for order '{orderId}'.",
                Status = StatusCodes.Status404NotFound
            })
            : Ok(payment);
    }

        [HttpPost("simulate-failure")]
    [SwaggerOperation(
        Summary = "Toggle payment failure simulation",
        OperationId = "SimulatePaymentFailure",
        Tags = ["Payments", "Testing"])]
    [ProducesResponseType(typeof(SimulateFailureResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SimulateFailure(
        [FromBody] SimulateFailureRequest request,
        CancellationToken cancellationToken)
    {
        await _mediator.Send(new ToggleFailureModeCommand(request.ShouldFail), cancellationToken);

        var statusMessage = request.ShouldFail
            ? "Payment failure simulation ENABLED. Next ProcessPayment will publish PaymentFailedEvent."
            : "Payment failure simulation DISABLED. ProcessPayment will process normally and publish PaymentProcessedEvent.";

        _logger.LogInformation(
            "Failure simulation flag updated via API: ShouldFail = {ShouldFail}",
            request.ShouldFail);

        return Ok(new SimulateFailureResponse(
            request.ShouldFail,
            statusMessage));
    }
}
