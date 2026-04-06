using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.InventoryService.Application.Commands.ReserveStock;
using SagaFlow.InventoryService.Application.Common.Interfaces;
using SagaFlow.InventoryService.Domain.Exceptions;

namespace SagaFlow.InventoryService.Application.Consumers;

/// <summary>
/// Handles <see cref="ReserveInventoryCommand"/> sent by the OrderStateMachine.
/// Implements idempotency: duplicate messages re-publish the success event without re-deducting stock.
/// Publishes <see cref="InventoryReservedEvent"/> on success.
/// Publishes <see cref="InventoryReservationFailedEvent"/> when stock is insufficient.
/// </summary>
public sealed class ReserveInventoryConsumer : IConsumer<ReserveInventoryCommand>
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<ReserveInventoryConsumer> _logger;

    public ReserveInventoryConsumer(
        IMediator mediator,
        IIdempotencyRepository idempotency,
        ILogger<ReserveInventoryConsumer> logger)
    {
        _mediator = mediator;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReserveInventoryCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ReserveInventory";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing ReserveInventory for Order {OrderId}, Product {ProductId}, Quantity {Quantity}",
            msg.OrderId, msg.ProductId, msg.Quantity);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate ReserveInventory message for Order {OrderId} (key: {Key}). Re-publishing success event.",
                msg.OrderId, key);

            await context.Publish(new InventoryReservedEvent
            {
                OrderId = msg.OrderId,
                ProductId = msg.ProductId,
                Quantity = msg.Quantity
            });
            return;
        }

        try
        {
            await _mediator.Send(new ReserveStockCommand(
                msg.OrderId,
                msg.ProductId,
                msg.Quantity,
                key), context.CancellationToken);

            await context.Publish(new InventoryReservedEvent
            {
                OrderId = msg.OrderId,
                ProductId = msg.ProductId,
                Quantity = msg.Quantity
            });

            _logger.LogInformation(
                "Inventory reserved for Order {OrderId}. Product {ProductId}, Quantity {Quantity}.",
                msg.OrderId, msg.ProductId, msg.Quantity);
        }
        catch (InsufficientStockException ex)
        {
            _logger.LogWarning(
                "Insufficient stock for Order {OrderId}: {Reason}",
                msg.OrderId, ex.Message);

            await context.Publish(new InventoryReservationFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "InsufficientStock"
            });
        }
    }
}
