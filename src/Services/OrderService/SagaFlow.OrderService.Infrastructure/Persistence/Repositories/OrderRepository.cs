using Microsoft.EntityFrameworkCore;
using SagaFlow.OrderService.Domain.Entities;
using SagaFlow.OrderService.Domain.Enums;
using SagaFlow.OrderService.Domain.Repositories;

namespace SagaFlow.OrderService.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly OrderDbContext _context;

    public OrderRepository(OrderDbContext context)
    {
        _context = context;
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetPageAsync(
        OrderState? state,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await BuildOrdersQuery(state)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(OrderState? state, CancellationToken cancellationToken = default)
        => await BuildOrdersQuery(state).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderHistory>> GetHistoryAsync(Guid orderId, CancellationToken cancellationToken = default)
        => await _context.OrderHistories
            .AsNoTracking()
            .Where(entry => entry.OrderId == orderId)
            .OrderBy(entry => entry.Timestamp)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        => await _context.Orders.AddAsync(order, cancellationToken);

    public async Task AddHistoryAsync(OrderHistory history, CancellationToken cancellationToken = default)
        => await _context.OrderHistories.AddAsync(history, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);

    private IQueryable<Order> BuildOrdersQuery(OrderState? state)
    {
        var query = _context.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .AsQueryable();

        if (state.HasValue)
            query = query.Where(order => order.State == state.Value);

        return query;
    }
}
