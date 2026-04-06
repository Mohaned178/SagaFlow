using MediatR;
using SagaFlow.PaymentService.Application.DTOs;
using SagaFlow.PaymentService.Domain.Repositories;

namespace SagaFlow.PaymentService.Application.Queries.GetPaymentByOrderId;

public sealed class GetPaymentByOrderIdQueryHandler : IRequestHandler<GetPaymentByOrderIdQuery, PaymentDto?>
{
    private readonly IPaymentRepository _payments;

    public GetPaymentByOrderIdQueryHandler(IPaymentRepository payments)
    {
        _payments = payments;
    }

    public async Task<PaymentDto?> Handle(GetPaymentByOrderIdQuery request, CancellationToken cancellationToken)
    {
        var payment = await _payments.GetByOrderIdAsync(request.OrderId, cancellationToken);

        if (payment is null)
            return null;

        return new PaymentDto(
            payment.Id,
            payment.OrderId,
            payment.CustomerId,
            payment.Amount,
            payment.Status,
            payment.TransactionId,
            payment.CreatedAt,
            payment.UpdatedAt);
    }
}
