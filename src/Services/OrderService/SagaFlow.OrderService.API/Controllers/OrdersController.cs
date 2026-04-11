using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.OrderService.API.Models.Requests;
using SagaFlow.OrderService.API.Models.Responses;
using SagaFlow.OrderService.Application.Commands.CancelOrder;
using SagaFlow.OrderService.Application.Commands.PlaceOrder;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Application.Queries.GetAllOrders;
using SagaFlow.OrderService.Application.Queries.GetOrderById;
using SagaFlow.OrderService.Application.Queries.GetOrderHistory;
using SagaFlow.OrderService.Domain.Enums;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

        [HttpPost]
    [SwaggerOperation(Summary = "Place an order", OperationId = "PlaceOrder", Tags = ["Orders"])]
    [ProducesResponseType(typeof(PlaceOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var orderId = await _mediator.Send(new PlaceOrderCommand(
            request.CustomerId,
            request.ProductId,
            request.Quantity,
            request.Amount,
            request.ShippingAddress), cancellationToken);

        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = orderId },
            new PlaceOrderResponse(
                orderId,
                OrderState.Pending.ToString(),
                "Pending"));
    }

        [HttpGet]
    [SwaggerOperation(Summary = "List orders", OperationId = "GetAllOrders", Tags = ["Orders"])]
    [ProducesResponseType(typeof(PagedResponse<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] string? state,
        CancellationToken cancellationToken,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        OrderState? stateFilter = null;

        if (pageNumber < 1)
            ModelState.AddModelError(nameof(pageNumber), "Page number must be greater than or equal to 1.");

        if (pageSize < 1 || pageSize > 100)
            ModelState.AddModelError(nameof(pageSize), "Page size must be between 1 and 100.");

        if (!string.IsNullOrWhiteSpace(state))
        {
            if (!Enum.TryParse<OrderState>(state, ignoreCase: true, out var parsedState))
            {
                ModelState.AddModelError(nameof(state), $"'{state}' is not a valid order state.");
            }
            else
            {
                stateFilter = parsedState;
            }
        }

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var orders = await _mediator.Send(new GetAllOrdersQuery(stateFilter, pageNumber, pageSize), cancellationToken);

        return Ok(new PagedResponse<OrderDto>(
            orders.Items,
            orders.PageNumber,
            orders.PageSize,
            orders.TotalCount,
            orders.TotalPages));
    }

        [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Get order by ID", OperationId = "GetOrderById", Tags = ["Orders"])]
    [ProducesResponseType(typeof(OrderDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);
        if (order is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Order not found",
                Detail = $"Order '{id}' not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var history = await _mediator.Send(new GetOrderHistoryQuery(id), cancellationToken);
        return Ok(OrderDetailsResponse.From(order, history));
    }

        [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Cancel an order", OperationId = "CancelOrder", Tags = ["Orders"])]
    [ProducesResponseType(typeof(CancelOrderResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        if (order is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Order not found",
                Detail = $"Order '{id}' not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        if (order.State == OrderState.Completed)
        {
            ModelState.AddModelError(nameof(id), "Completed orders cannot be cancelled.");
            return ValidationProblem(ModelState);
        }

        if (order.State == OrderState.Cancelled)
        {
            ModelState.AddModelError(nameof(id), "Order is already cancelled.");
            return ValidationProblem(ModelState);
        }

        await _mediator.Send(new CancelOrderCommand(id), cancellationToken);

        return Accepted(new CancelOrderResponse(
            id,
            "Cancellation request accepted."));
    }

        [HttpGet("{id:guid}/history")]
    [SwaggerOperation(Summary = "Get order history", OperationId = "GetOrderHistory", Tags = ["Orders"])]
    [ProducesResponseType(typeof(IReadOnlyList<OrderHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderHistory(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        if (order is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Order not found",
                Detail = $"Order '{id}' not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var history = await _mediator.Send(new GetOrderHistoryQuery(id), cancellationToken);
        return Ok(history);
    }
}
