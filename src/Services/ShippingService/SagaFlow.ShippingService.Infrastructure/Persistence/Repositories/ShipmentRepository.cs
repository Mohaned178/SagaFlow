using Microsoft.EntityFrameworkCore;
using SagaFlow.ShippingService.Domain.Entities;
using SagaFlow.ShippingService.Domain.Repositories;
using SagaFlow.ShippingService.Infrastructure.Persistence;

namespace SagaFlow.ShippingService.Infrastructure.Persistence.Repositories;

public sealed class ShipmentRepository : IShipmentRepository
{
    private readonly ShippingDbContext _context;

    public ShipmentRepository(ShippingDbContext context)
    {
        _context = context;
    }

    public async Task<Shipment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Shipments
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<Shipment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => await _context.Shipments
            .FirstOrDefaultAsync(s => s.OrderId == orderId, cancellationToken);

    public async Task AddAsync(Shipment shipment, CancellationToken cancellationToken = default)
        => await _context.Shipments.AddAsync(shipment, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
