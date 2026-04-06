using SagaFlow.ShippingService.Domain.Enums;

namespace SagaFlow.ShippingService.Application.DTOs;

/// <summary>
/// Read-only projection of a Shipment entity returned by API endpoints.
/// </summary>
public record ShipmentDto(
    Guid Id,
    Guid OrderId,
    string CustomerId,
    string Address,
    ShipmentStatus Status,
    string? TrackingNumber,
    DateTime CreatedAt,
    DateTime UpdatedAt);
