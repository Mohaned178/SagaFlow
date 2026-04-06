using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.API.Models.Responses;

public sealed record OrderDetailsResponse(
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
    DateTime UpdatedAt,
    IReadOnlyList<OrderHistoryDto> Timeline)
{
    public static OrderDetailsResponse From(OrderDto order, IReadOnlyList<OrderHistoryDto> timeline) =>
        new(
            order.Id,
            order.CustomerId,
            order.ProductId,
            order.Quantity,
            order.Amount,
            order.ShippingAddress,
            order.State,
            order.CurrentSagaState,
            order.FailureReason,
            order.CreatedAt,
            order.UpdatedAt,
            timeline);
}
