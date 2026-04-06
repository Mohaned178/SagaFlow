using MediatR;
using SagaFlow.OrderService.Application.DTOs;

namespace SagaFlow.OrderService.Application.Queries.GetOrderById;

public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDto?>;
