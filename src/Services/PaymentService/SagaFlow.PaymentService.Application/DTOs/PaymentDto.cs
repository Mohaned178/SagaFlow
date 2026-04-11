using SagaFlow.PaymentService.Domain.Enums;

namespace SagaFlow.PaymentService.Application.DTOs;

public record PaymentDto(
    Guid Id,
    Guid OrderId,
    string CustomerId,
    decimal Amount,
    PaymentStatus Status,
    string? TransactionId,
    DateTime CreatedAt,
    DateTime UpdatedAt);
