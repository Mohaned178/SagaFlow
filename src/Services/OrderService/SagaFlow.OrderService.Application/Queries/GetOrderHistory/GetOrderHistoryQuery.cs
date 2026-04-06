using MediatR;
using SagaFlow.OrderService.Application.DTOs;

namespace SagaFlow.OrderService.Application.Queries.GetOrderHistory;

public record GetOrderHistoryQuery(Guid OrderId) : IRequest<IReadOnlyList<OrderHistoryDto>>;
