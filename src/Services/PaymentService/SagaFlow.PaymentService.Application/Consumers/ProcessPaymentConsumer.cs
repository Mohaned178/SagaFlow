using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Domain.Entities;
using SagaFlow.PaymentService.Domain.Repositories;

namespace SagaFlow.PaymentService.Application.Consumers;

/// <summary>
/// Handles <see cref="ProcessPaymentCommand"/> sent by the OrderStateMachine.
///
/// Behavior:
///   - Always performs an idempotency check first. Duplicate messages re-publish the
///     original outcome event without mutating state again.
///   - If <see cref="IFailureSimulationService.ShouldFail"/> is true, publishes
///     <see cref="PaymentFailedEvent"/> (triggers Saga compensation: release inventory → cancel order).
///   - Otherwise, creates a Payment entity with a generated TransactionId and publishes
///     <see cref="PaymentProcessedEvent"/> (triggers Saga to proceed to CreateShipment).
/// </summary>
public sealed class ProcessPaymentConsumer : IConsumer<ProcessPaymentCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<ProcessPaymentConsumer> _logger;

    public ProcessPaymentConsumer(
        IPaymentRepository payments,
        IIdempotencyRepository idempotency,
        IFailureSimulationService failureSimulation,
        ILogger<ProcessPaymentConsumer> logger)
    {
        _payments = payments;
        _idempotency = idempotency;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProcessPaymentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ProcessPayment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing payment for Order {OrderId}, Customer {CustomerId}, Amount {Amount:C}",
            msg.OrderId, msg.CustomerId, msg.Amount);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate ProcessPayment message for Order {OrderId} (key: {Key}). Re-publishing original outcome.",
                msg.OrderId, key);

            await RepublishOutcomeAsync(context, msg.OrderId);
            return;
        }

        if (_failureSimulation.ShouldFail)
        {
            _logger.LogWarning(
                "Payment failure simulation is ACTIVE for Order {OrderId}. Publishing PaymentFailedEvent.",
                msg.OrderId);

            var payment = Payment.Create(msg.OrderId, msg.Amount, msg.CustomerId);
            payment.MarkFailed();

            await _idempotency.StageAsync(key, context.CancellationToken);
            await _payments.AddAsync(payment, context.CancellationToken);
            await _payments.SaveChangesAsync(context.CancellationToken);

            await context.Publish(new PaymentFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "PaymentFailed"
            });
            return;
        }

        var transactionId = $"TXN-{Guid.NewGuid():N}".ToUpperInvariant();
        var processedPayment = Payment.Create(msg.OrderId, msg.Amount, msg.CustomerId);
        processedPayment.MarkProcessed(transactionId);

        await _idempotency.StageAsync(key, context.CancellationToken);

        await _payments.AddAsync(processedPayment, context.CancellationToken);
        await _payments.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new PaymentProcessedEvent
        {
            OrderId = msg.OrderId,
            TransactionId = transactionId
        });

        _logger.LogInformation(
            "Payment processed for Order {OrderId}. TransactionId: {TransactionId}",
            msg.OrderId, transactionId);
    }

    /// <summary>
    /// Re-publishes the correct outcome event for a duplicate message.
    /// Looks up the persisted payment to determine whether it was processed or failed.
    /// </summary>
    private async Task RepublishOutcomeAsync(ConsumeContext<ProcessPaymentCommand> context, Guid orderId)
    {
        var payment = await _payments.GetByOrderIdAsync(orderId, context.CancellationToken);

        if (payment?.TransactionId is not null)
        {
            await context.Publish(new PaymentProcessedEvent
            {
                OrderId = orderId,
                TransactionId = payment.TransactionId
            });
        }
        else
        {
            await context.Publish(new PaymentFailedEvent
            {
                OrderId = orderId,
                Reason = "PaymentFailed"
            });
        }
    }
}
