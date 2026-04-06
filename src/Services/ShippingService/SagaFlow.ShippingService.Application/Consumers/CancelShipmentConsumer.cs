using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Domain.Repositories;

namespace SagaFlow.ShippingService.Application.Consumers;

/// <summary>
/// Handles <see cref="CancelShipmentCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs after a shipment was successfully created but a downstream failure
/// requires the entire saga to be rolled back.
///
/// Idempotency: duplicate cancel messages are safely ignored. Critical because the Saga
/// state machine may retry compensation if it doesn't receive a timely response.
/// </summary>
public sealed class CancelShipmentConsumer : IConsumer<CancelShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<CancelShipmentConsumer> _logger;

    public CancelShipmentConsumer(
        IShipmentRepository shipments,
        IIdempotencyRepository idempotency,
        ILogger<CancelShipmentConsumer> logger)
    {
        _shipments = shipments;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CancelShipmentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:CancelShipment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing CancelShipment for Order {OrderId}",
            msg.OrderId);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            var existingShipment = await _shipments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

            _logger.LogWarning(
                "[COMPENSATION] Duplicate CancelShipment message for Order {OrderId} (key: {Key}). Re-publishing shipment cancellation.",
                msg.OrderId, key);

            if (existingShipment is not null)
            {
                await context.Publish(new ShipmentCancelledEvent
                {
                    OrderId = msg.OrderId,
                    TrackingNumber = existingShipment.TrackingNumber ?? string.Empty
                });
            }

            return;
        }

        var shipment = await _shipments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

        if (shipment is null)
        {
            _logger.LogWarning(
                "[COMPENSATION] No shipment record found for Order {OrderId}. " +
                "Nothing to cancel — may have failed before creation. Skipping.",
                msg.OrderId);
            return;
        }

        shipment.MarkCancelled();

        await _idempotency.StageAsync(key, context.CancellationToken);
        await _shipments.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation(
            "[COMPENSATION] Shipment cancelled for Order {OrderId}. " +
            "TrackingNumber: {TrackingNumber}. " +
            "This is a compensating transaction — the order saga is being rolled back.",
            msg.OrderId, shipment.TrackingNumber);

        await context.Publish(new ShipmentCancelledEvent
        {
            OrderId = msg.OrderId,
            TrackingNumber = shipment.TrackingNumber ?? string.Empty
        });
    }
}
