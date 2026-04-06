using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Application.Abstractions;

public interface IOrderSagaPersistence
{
    Task RecordTransitionAsync(
        Guid orderId,
        string eventName,
        string fromState,
        string toState,
        bool isSuccess,
        OrderState? orderState,
        string? failureReason,
        string? details,
        CancellationToken cancellationToken = default);

    Task RecordEventAsync(
        Guid orderId,
        string eventName,
        string currentState,
        bool isSuccess,
        string? details,
        CancellationToken cancellationToken = default);
}
