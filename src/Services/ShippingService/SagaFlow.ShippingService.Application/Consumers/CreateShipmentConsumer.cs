using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Domain.Entities;
using SagaFlow.ShippingService.Domain.Repositories;

namespace SagaFlow.ShippingService.Application.Consumers;

/// <summary>
/// Handles <see cref="CreateShipmentCommand"/> sent by the OrderStateMachine.
///
/// Behavior:
///   - Always performs an idempotency check first. Duplicate messages re-publish the
///     original outcome event without mutating state again.
///   - If <see cref="IFailureSimulationService.ShouldFail"/> is true, publishes
///     <see cref="ShipmentFailedEvent"/> (triggers Saga's most complex compensation:
///     RefundPayment → ReleaseInventory → Cancel).
///   - Otherwise, generates a fake tracking number, persists the shipment, and publishes
///     <see cref="ShipmentCreatedEvent"/> (triggers Saga to transition to Completed).
/// </summary>
public sealed class CreateShipmentConsumer : IConsumer<CreateShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<CreateShipmentConsumer> _logger;

    public CreateShipmentConsumer(
        IShipmentRepository shipments,
        IIdempotencyRepository idempotency,
        IFailureSimulationService failureSimulation,
        ILogger<CreateShipmentConsumer> logger)
    {
        _shipments = shipments;
        _idempotency = idempotency;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CreateShipmentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:CreateShipment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing CreateShipment for Order {OrderId}, Customer {CustomerId}, Address: {Address}",
            msg.OrderId, msg.CustomerId, msg.Address);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate CreateShipment message for Order {OrderId} (key: {Key}). Re-publishing original outcome.",
                msg.OrderId, key);

            await RepublishOutcomeAsync(context, msg.OrderId);
            return;
        }

        if (_failureSimulation.ShouldFail)
        {
            _logger.LogWarning(
                "Shipment failure simulation is ACTIVE for Order {OrderId}. Publishing ShipmentFailedEvent.",
                msg.OrderId);

            var failedShipment = Shipment.Create(msg.OrderId, msg.CustomerId, msg.Address);
            failedShipment.MarkFailed();

            await _idempotency.StageAsync(key, context.CancellationToken);
            await _shipments.AddAsync(failedShipment, context.CancellationToken);
            await _shipments.SaveChangesAsync(context.CancellationToken);

            await context.Publish(new ShipmentFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "ShippingFailed"
            });
            return;
        }

        var trackingNumber = $"SFW-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var shipment = Shipment.Create(msg.OrderId, msg.CustomerId, msg.Address);
        shipment.MarkCreated(trackingNumber);

        await _idempotency.StageAsync(key, context.CancellationToken);

        await _shipments.AddAsync(shipment, context.CancellationToken);
        await _shipments.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new ShipmentCreatedEvent
        {
            OrderId = msg.OrderId,
            TrackingNumber = trackingNumber
        });

        _logger.LogInformation(
            "Shipment created for Order {OrderId}. TrackingNumber: {TrackingNumber}, Address: {Address}",
            msg.OrderId, trackingNumber, msg.Address);
    }

    /// <summary>
    /// Re-publishes the correct outcome event for a duplicate message.
    /// Looks up the persisted shipment to determine whether it was created or failed.
    /// </summary>
    private async Task RepublishOutcomeAsync(ConsumeContext<CreateShipmentCommand> context, Guid orderId)
    {
        var shipment = await _shipments.GetByOrderIdAsync(orderId, context.CancellationToken);

        if (shipment?.TrackingNumber is not null)
        {
            await context.Publish(new ShipmentCreatedEvent
            {
                OrderId = orderId,
                TrackingNumber = shipment.TrackingNumber
            });
        }
        else
        {
            await context.Publish(new ShipmentFailedEvent
            {
                OrderId = orderId,
                Reason = "ShippingFailed"
            });
        }
    }
}
