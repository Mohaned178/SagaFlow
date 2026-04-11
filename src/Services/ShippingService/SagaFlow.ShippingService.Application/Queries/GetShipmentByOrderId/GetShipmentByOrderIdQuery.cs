using MediatR;
using SagaFlow.ShippingService.Application.DTOs;

namespace SagaFlow.ShippingService.Application.Queries.GetShipmentByOrderId;

public record GetShipmentByOrderIdQuery(Guid OrderId) : IRequest<ShipmentDto?>;
