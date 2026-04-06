using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Domain.Entities;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Infrastructure.Persistence;

public sealed class OrderSagaPersistence : IOrderSagaPersistence
{
    private readonly OrderDbContext _dbContext;

    public OrderSagaPersistence(OrderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task RecordTransitionAsync(
        Guid orderId,
        string eventName,
        string fromState,
        string toState,
        bool isSuccess,
        OrderState? orderState,
        string? failureReason,
        string? details,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders.FindAsync([orderId], cancellationToken)
            ?? throw new InvalidOperationException($"Order '{orderId}' was not found.");

        order.SetCurrentSagaState(toState);

        if (!string.IsNullOrWhiteSpace(failureReason) && orderState != OrderState.Cancelled)
            order.SetFailureReason(failureReason);

        if (orderState.HasValue)
        {
            switch (orderState.Value)
            {
                case OrderState.Pending:
                    break;
                case OrderState.InventoryReserved:
                    order.MarkInventoryReserved();
                    break;
                case OrderState.PaymentProcessed:
                    order.MarkPaymentProcessed();
                    break;
                case OrderState.Completed:
                    order.MarkCompleted();
                    break;
                case OrderState.Cancelled:
                    order.MarkCancelled(failureReason);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(orderState));
            }
        }

        _dbContext.OrderHistories.Add(OrderHistory.Create(
            orderId,
            eventName,
            fromState,
            toState,
            isSuccess,
            details));

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordEventAsync(
        Guid orderId,
        string eventName,
        string currentState,
        bool isSuccess,
        string? details,
        CancellationToken cancellationToken = default)
    {
        _dbContext.OrderHistories.Add(OrderHistory.Create(
            orderId,
            eventName,
            currentState,
            currentState,
            isSuccess,
            details));

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
