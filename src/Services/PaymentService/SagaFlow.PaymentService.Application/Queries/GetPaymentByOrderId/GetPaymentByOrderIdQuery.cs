using MediatR;
using SagaFlow.PaymentService.Application.DTOs;

namespace SagaFlow.PaymentService.Application.Queries.GetPaymentByOrderId;

public record GetPaymentByOrderIdQuery(Guid OrderId) : IRequest<PaymentDto?>;
