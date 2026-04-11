using SagaFlow.ShippingService.Domain.Enums;

namespace SagaFlow.ShippingService.Application.DTOs;

public record ShipmentDto(
    Guid Id,
    Guid OrderId,
    string CustomerId,
    string Address,
    ShipmentStatus Status,
    string? TrackingNumber,
    DateTime CreatedAt,
    DateTime UpdatedAt);
