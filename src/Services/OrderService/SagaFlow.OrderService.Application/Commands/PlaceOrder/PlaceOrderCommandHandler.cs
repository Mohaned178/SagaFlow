using MassTransit;
using MediatR;
using SagaFlow.Contracts.Events;
using SagaFlow.OrderService.Domain.Entities;
using SagaFlow.OrderService.Domain.Repositories;

namespace SagaFlow.OrderService.Application.Commands.PlaceOrder;

public sealed class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, Guid>
{
    private readonly IOrderRepository _orders;
    private readonly IPublishEndpoint _publishEndpoint;

    public PlaceOrderCommandHandler(IOrderRepository orders, IPublishEndpoint publishEndpoint)
    {
        _orders = orders;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Guid> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        var order = Order.Create(
            request.CustomerId,
            request.ProductId,
            request.Quantity,
            request.Amount,
            request.ShippingAddress);

        await _orders.AddAsync(order, cancellationToken);
        await _orders.SaveChangesAsync(cancellationToken);

        await _publishEndpoint.Publish(new OrderPlacedEvent
        {
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            Amount = order.Amount,
            ShippingAddress = order.ShippingAddress
        }, cancellationToken);

        return order.Id;
    }
}
