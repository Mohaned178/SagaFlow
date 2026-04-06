using SagaFlow.OrderService.Domain.Entities;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Domain.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetPageAsync(
        OrderState? state,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<int> CountAsync(OrderState? state, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderHistory>> GetHistoryAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
    Task AddHistoryAsync(OrderHistory history, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
