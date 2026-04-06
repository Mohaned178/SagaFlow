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

/// <summary>
/// Provides read access to payment records and controls the failure simulation toggle.
///
/// Payments are created automatically by <c>ProcessPaymentConsumer</c> when the OrderStateMachine
/// dispatches a <c>ProcessPaymentCommand</c> via RabbitMQ. Use these endpoints to:
/// - Inspect the status of a payment for a given order.
/// - Toggle the failure simulation flag to demonstrate Saga compensation paths.
/// </summary>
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

    /// <summary>Get the payment record for a given order ID.</summary>
    /// <remarks>
    /// Returns the full payment details including current status and transaction ID (if processed).
    ///
    /// **Payment lifecycle:**
    /// - `Pending` → payment created, awaiting processing (transient — should not stay here long)
    /// - `Processed` → payment successful, `transactionId` is populated
    /// - `Failed` → payment deliberately failed via simulation toggle
    /// - `Refunded` → compensation triggered by a downstream shipping failure
    ///
    ///     GET /api/payments/{orderId}
    ///
    /// **Example response:**
    ///
    ///     {
    ///         "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    ///         "orderId": "b3fc2c96-3f66-afa6-5717-4562b3fc2c96",
    ///         "customerId": "customer-42",
    ///         "amount": 199.99,
    ///         "status": "Processed",
    ///         "transactionId": "TXN-A1B2C3D4E5F6789012345678901234",
    ///         "createdAt": "2024-01-15T10:30:00Z",
    ///         "updatedAt": "2024-01-15T10:30:02Z"
    ///     }
    /// </remarks>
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

    /// <summary>Toggle the payment failure simulation flag.</summary>
    /// <remarks>
    /// Controls whether the next <c>ProcessPaymentCommand</c> received via RabbitMQ will succeed or fail.
    ///
    /// **When `shouldFail = true`:**
    /// The `ProcessPaymentConsumer` publishes `PaymentFailedEvent`, triggering the Saga compensation path:
    /// → ReleaseInventory → Cancel Order
    ///
    /// **When `shouldFail = false`:**
    /// The `ProcessPaymentConsumer` processes normally, publishes `PaymentProcessedEvent`, and
    /// the saga continues to the shipping step.
    ///
    /// **Demo workflow:**
    /// 1. Set `shouldFail = true` here.
    /// 2. Place an order via Order Service `POST /api/orders`.
    /// 3. Watch the Order status transition to `Cancelled` and inventory be released.
    /// 4. Set `shouldFail = false` to restore normal operation.
    ///
    ///     POST /api/payments/simulate-failure
    ///     { "shouldFail": true }
    ///
    /// **Example response:**
    ///
    ///     {
    ///         "shouldFail": true,
    ///         "message": "Payment failure simulation ENABLED. Next ProcessPayment will publish PaymentFailedEvent."
    ///     }
    /// </remarks>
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
