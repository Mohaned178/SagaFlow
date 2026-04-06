using MediatR;
using SagaFlow.ShippingService.Application.DTOs;
using SagaFlow.ShippingService.Domain.Repositories;

namespace SagaFlow.ShippingService.Application.Queries.GetShipmentByOrderId;

public sealed class GetShipmentByOrderIdQueryHandler : IRequestHandler<GetShipmentByOrderIdQuery, ShipmentDto?>
{
    private readonly IShipmentRepository _shipments;

    public GetShipmentByOrderIdQueryHandler(IShipmentRepository shipments)
    {
        _shipments = shipments;
    }

    public async Task<ShipmentDto?> Handle(GetShipmentByOrderIdQuery request, CancellationToken cancellationToken)
    {
        var shipment = await _shipments.GetByOrderIdAsync(request.OrderId, cancellationToken);

        if (shipment is null)
            return null;

        return new ShipmentDto(
            shipment.Id,
            shipment.OrderId,
            shipment.CustomerId,
            shipment.Address,
            shipment.Status,
            shipment.TrackingNumber,
            shipment.CreatedAt,
            shipment.UpdatedAt);
    }
}
