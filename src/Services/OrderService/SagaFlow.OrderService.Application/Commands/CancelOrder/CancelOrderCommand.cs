using MediatR;

namespace SagaFlow.OrderService.Application.Commands.CancelOrder;

public record CancelOrderCommand(Guid OrderId) : IRequest;
