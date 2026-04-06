using MediatR;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Domain.Repositories;

namespace SagaFlow.OrderService.Application.Queries.GetOrderById;

public sealed class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDto?>
{
    private readonly IOrderRepository _orders;

    public GetOrderByIdQueryHandler(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<OrderDto?> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByIdAsync(request.OrderId, cancellationToken);

        return order is null
            ? null
            : new OrderDto(
                order.Id,
                order.CustomerId,
                order.ProductId,
                order.Quantity,
                order.Amount,
                order.ShippingAddress,
                order.State,
                order.CurrentSagaState,
                order.FailureReason,
                order.CreatedAt,
                order.UpdatedAt);
    }
}
