using MediatR;
using SagaFlow.PaymentService.Application.DTOs;

namespace SagaFlow.PaymentService.Application.Queries.GetPaymentByOrderId;

/// <summary>
/// Returns the payment associated with the given order ID.
/// Returns null if no payment exists for the order yet.
/// </summary>
public record GetPaymentByOrderIdQuery(Guid OrderId) : IRequest<PaymentDto?>;
