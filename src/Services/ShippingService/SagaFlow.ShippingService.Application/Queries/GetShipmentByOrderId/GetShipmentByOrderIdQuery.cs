using MediatR;
using SagaFlow.ShippingService.Application.DTOs;

namespace SagaFlow.ShippingService.Application.Queries.GetShipmentByOrderId;

/// <summary>
/// Returns the shipment associated with the given order ID.
/// Returns null if no shipment exists for the order yet.
/// </summary>
public record GetShipmentByOrderIdQuery(Guid OrderId) : IRequest<ShipmentDto?>;
