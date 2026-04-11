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
