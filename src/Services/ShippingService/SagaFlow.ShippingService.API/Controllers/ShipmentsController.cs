using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.ShippingService.API.Models.Requests;
using SagaFlow.ShippingService.API.Models.Responses;
using SagaFlow.ShippingService.Application.Commands.ToggleFailureMode;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Application.DTOs;
using SagaFlow.ShippingService.Application.Queries.GetShipmentByOrderId;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.ShippingService.API.Controllers;

/// <summary>
/// Provides read access to shipment records and controls the failure simulation toggle.
///
/// Shipments are created automatically by <c>CreateShipmentConsumer</c> when the OrderStateMachine
/// dispatches a <c>CreateShipmentCommand</c> via RabbitMQ. Use these endpoints to:
/// - Inspect the status and tracking number of a shipment for a given order.
/// - Toggle the failure simulation flag to demonstrate the Saga's 2-step compensation chain
///   (RefundPayment → ReleaseInventory → Cancel).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ShipmentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<ShipmentsController> _logger;

    public ShipmentsController(
        IMediator mediator,
        IFailureSimulationService failureSimulation,
        ILogger<ShipmentsController> logger)
    {
        _mediator = mediator;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    /// <summary>Get the shipment record for a given order ID.</summary>
    /// <remarks>
    /// Returns the full shipment details including current status and tracking number (if created).
    ///
    /// **Shipment lifecycle:**
    /// - `Pending` → shipment record created, delivery not yet arranged (transient)
    /// - `Created` → shipment successfully arranged, `trackingNumber` is populated
    /// - `Failed` → shipment deliberately failed via simulation toggle
    /// - `Cancelled` → compensation triggered by a downstream failure (e.g., manual cancellation)
    ///
    ///     GET /api/shipments/{orderId}
    ///
    /// **Example response (successful shipment):**
    ///
    ///     {
    ///         "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    ///         "orderId": "b3fc2c96-3f66-afa6-5717-4562b3fc2c96",
    ///         "customerId": "customer-42",
    ///         "address": "123 Main Street, New York, NY 10001",
    ///         "status": "Created",
    ///         "trackingNumber": "SFW-20240115-A1B2C3D4",
    ///         "createdAt": "2024-01-15T10:30:00Z",
    ///         "updatedAt": "2024-01-15T10:30:02Z"
    ///     }
    /// </remarks>
    [HttpGet("{orderId:guid}")]
    [SwaggerOperation(
        Summary = "Get shipment by order ID",
        OperationId = "GetShipmentByOrderId",
        Tags = ["Shipments"])]
    [ProducesResponseType(typeof(ShipmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetShipmentByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var shipment = await _mediator.Send(new GetShipmentByOrderIdQuery(orderId), cancellationToken);

        return shipment is null
            ? NotFound(new ProblemDetails
            {
                Title = "Shipment not found",
                Detail = $"No shipment found for order '{orderId}'.",
                Status = StatusCodes.Status404NotFound
            })
            : Ok(shipment);
    }

    /// <summary>Toggle the shipment failure simulation flag.</summary>
    /// <remarks>
    /// Controls whether the next <c>CreateShipmentCommand</c> received via RabbitMQ will succeed or fail.
    ///
    /// **When `shouldFail = true`:**
    /// The `CreateShipmentConsumer` publishes `ShipmentFailedEvent`, triggering the Saga's
    /// most complex 2-step compensation chain:
    /// → RefundPayment → ReleaseInventory → Cancel Order
    ///
    /// **When `shouldFail = false`:**
    /// The `CreateShipmentConsumer` creates a shipment normally, assigns a tracking number,
    /// publishes `ShipmentCreatedEvent`, and the Saga transitions to the final `Completed` state.
    ///
    /// **Demo workflow for shipping failure:**
    /// 1. Set `shouldFail = true` here.
    /// 2. Place an order via Order Service `POST /api/orders`.
    /// 3. Watch the saga: inventory reserved → payment processed → shipment FAILS.
    /// 4. Compensation chain fires: payment refunded → inventory released → order cancelled.
    /// 5. Set `shouldFail = false` to restore normal operation.
    ///
    ///     POST /api/shipments/simulate-failure
    ///     { "shouldFail": true }
    ///
    /// **Example response:**
    ///
    ///     {
    ///         "shouldFail": true,
    ///         "message": "Shipment failure simulation ENABLED. Next CreateShipment will publish ShipmentFailedEvent."
    ///     }
    /// </remarks>
    [HttpPost("simulate-failure")]
    [SwaggerOperation(
        Summary = "Toggle shipment failure simulation",
        OperationId = "SimulateShipmentFailure",
        Tags = ["Shipments", "Testing"])]
    [ProducesResponseType(typeof(SimulateFailureResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SimulateFailure(
        [FromBody] SimulateFailureRequest request,
        CancellationToken cancellationToken)
    {
        await _mediator.Send(new ToggleFailureModeCommand(request.ShouldFail), cancellationToken);

        var statusMessage = request.ShouldFail
            ? "Shipment failure simulation ENABLED. Next CreateShipment will publish ShipmentFailedEvent."
            : "Shipment failure simulation DISABLED. CreateShipment will proceed normally and publish ShipmentCreatedEvent.";

        _logger.LogInformation(
            "Failure simulation flag updated via API: ShouldFail = {ShouldFail}",
            request.ShouldFail);

        return Ok(new SimulateFailureResponse(
            request.ShouldFail,
            statusMessage));
    }
}
