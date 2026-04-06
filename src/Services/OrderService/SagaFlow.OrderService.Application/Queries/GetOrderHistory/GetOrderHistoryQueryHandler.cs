using MediatR;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Domain.Repositories;

namespace SagaFlow.OrderService.Application.Queries.GetOrderHistory;

public sealed class GetOrderHistoryQueryHandler : IRequestHandler<GetOrderHistoryQuery, IReadOnlyList<OrderHistoryDto>>
{
    private readonly IOrderRepository _orders;

    public GetOrderHistoryQueryHandler(IOrderRepository orders)
    {
        _orders = orders;
    }

    public async Task<IReadOnlyList<OrderHistoryDto>> Handle(GetOrderHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await _orders.GetHistoryAsync(request.OrderId, cancellationToken);

        return history
            .Select(entry => new OrderHistoryDto(
                entry.Event,
                entry.FromState,
                entry.ToState,
                entry.IsSuccess,
                entry.Details,
                entry.Timestamp))
            .ToList();
    }
}
