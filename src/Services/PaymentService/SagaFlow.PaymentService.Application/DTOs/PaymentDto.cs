using SagaFlow.PaymentService.Domain.Enums;

namespace SagaFlow.PaymentService.Application.DTOs;

/// <summary>
/// Read-only projection of a Payment entity returned by API endpoints.
/// Hides internal EF Core state and exposes only what consumers need.
/// </summary>
public record PaymentDto(
    Guid Id,
    Guid OrderId,
    string CustomerId,
    decimal Amount,
    PaymentStatus Status,
    string? TransactionId,
    DateTime CreatedAt,
    DateTime UpdatedAt);
