using MediatR;

namespace SagaFlow.OrderService.Application.Commands.PlaceOrder;

public record PlaceOrderCommand(
    string CustomerId,
    Guid ProductId,
    int Quantity,
    decimal Amount,
    string ShippingAddress) : IRequest<Guid>;
