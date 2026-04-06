using MediatR;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Domain.Repositories;

namespace SagaFlow.OrderService.Application.Queries.GetAllOrders;

public sealed class GetAllOrdersQueryHandler : IRequestHandler<GetAllOrdersQuery, PagedResult<OrderDto>>
{
    private readonly IOrderRepository _orders;

    public GetAllOrdersQueryHandler(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<PagedResult<OrderDto>> Handle(GetAllOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await _orders.GetPageAsync(
            request.State,
            request.PageNumber,
            request.PageSize,
            cancellationToken);
        var totalCount = await _orders.CountAsync(request.State, cancellationToken);

        var items = orders
            .Select(order => new OrderDto(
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
                order.UpdatedAt))
            .ToList();

        return new PagedResult<OrderDto>(
            items,
            request.PageNumber,
            request.PageSize,
            totalCount);
    }
}
