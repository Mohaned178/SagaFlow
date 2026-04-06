using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Application.DTOs;

public record OrderDto(
    Guid Id,
    string CustomerId,
    Guid ProductId,
    int Quantity,
    decimal Amount,
    string ShippingAddress,
    OrderState State,
    string CurrentSagaState,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime UpdatedAt);
