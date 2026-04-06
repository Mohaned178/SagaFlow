using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Tests.Sagas;

internal sealed class NoOpOrderSagaPersistence : IOrderSagaPersistence
{
    public Task RecordTransitionAsync(
        Guid orderId,
        string eventName,
        string fromState,
        string toState,
        bool isSuccess,
        OrderState? orderState,
        string? failureReason,
        string? details,
        CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RecordEventAsync(
        Guid orderId,
        string eventName,
        string currentState,
        bool isSuccess,
        string? details,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
