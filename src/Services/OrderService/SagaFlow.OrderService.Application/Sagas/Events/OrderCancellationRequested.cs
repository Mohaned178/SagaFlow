namespace SagaFlow.OrderService.Application.Sagas.Events;

public record OrderCancellationRequested
{
    public Guid OrderId { get; init; }
}
