using MassTransit;
using MediatR;
using SagaFlow.OrderService.Application.Sagas.Events;

namespace SagaFlow.OrderService.Application.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand>
{
    private readonly IPublishEndpoint _publishEndpoint;

    public CancelOrderCommandHandler(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        await _publishEndpoint.Publish(new OrderCancellationRequested
        {
            OrderId = request.OrderId
        }, cancellationToken);
    }
}
