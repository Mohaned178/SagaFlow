using MediatR;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Application.Queries.GetAllOrders;

public record GetAllOrdersQuery(
    OrderState? State,
    int PageNumber,
    int PageSize) : IRequest<PagedResult<OrderDto>>;
