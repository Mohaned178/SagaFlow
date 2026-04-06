using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Domain.Repositories;

namespace SagaFlow.PaymentService.Application.Consumers;

/// <summary>
/// Handles <see cref="RefundPaymentCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs when shipping fails — it marks the payment as Refunded so the
/// order can be cleanly cancelled.
///
/// Idempotency: duplicate refund messages are safely ignored. This is critical because
/// the Saga state machine may retry compensation if it doesn't receive a timely response.
/// </summary>
public sealed class RefundPaymentConsumer : IConsumer<RefundPaymentCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<RefundPaymentConsumer> _logger;

    public RefundPaymentConsumer(
        IPaymentRepository payments,
        IIdempotencyRepository idempotency,
        ILogger<RefundPaymentConsumer> logger)
    {
        _payments = payments;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<RefundPaymentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:RefundPayment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing RefundPayment for Order {OrderId}, Amount {Amount:C}",
            msg.OrderId, msg.Amount);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            var existingPayment = await _payments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

            _logger.LogWarning(
                "[COMPENSATION] Duplicate RefundPayment message for Order {OrderId} (key: {Key}). Re-publishing refund completion.",
                msg.OrderId, key);

            if (existingPayment is not null)
            {
                await context.Publish(new PaymentRefundedEvent
                {
                    OrderId = msg.OrderId,
                    TransactionId = existingPayment.TransactionId ?? string.Empty
                });
            }

            return;
        }

        var payment = await _payments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

        if (payment is null)
        {
            _logger.LogWarning(
                "[COMPENSATION] No payment record found for Order {OrderId}. " +
                "Nothing to refund — may have failed before processing. Skipping.",
                msg.OrderId);
            return;
        }

        payment.MarkRefunded();

        await _idempotency.StageAsync(key, context.CancellationToken);
        await _payments.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation(
            "[COMPENSATION] Payment refunded for Order {OrderId}. " +
            "Original TransactionId: {TransactionId}, Amount: {Amount:C}. " +
            "This is a compensating transaction triggered by a downstream shipping failure.",
            msg.OrderId, payment.TransactionId, msg.Amount);

        await context.Publish(new PaymentRefundedEvent
        {
            OrderId = msg.OrderId,
            TransactionId = payment.TransactionId ?? string.Empty
        });
    }
}
