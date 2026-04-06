using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.InventoryService.Application.Commands.ReleaseStock;
using SagaFlow.InventoryService.Application.Common.Interfaces;

namespace SagaFlow.InventoryService.Application.Consumers;

/// <summary>
/// Handles <see cref="ReleaseInventoryCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs when payment or shipping fails — it restores previously reserved stock.
/// Implements idempotency: duplicate compensation messages do not double-restore stock.
/// </summary>
public sealed class ReleaseInventoryConsumer : IConsumer<ReleaseInventoryCommand>
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<ReleaseInventoryConsumer> _logger;

    public ReleaseInventoryConsumer(
        IMediator mediator,
        IIdempotencyRepository idempotency,
        ILogger<ReleaseInventoryConsumer> logger)
    {
        _mediator = mediator;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReleaseInventoryCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ReleaseInventory";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing ReleaseInventory for Order {OrderId}, Product {ProductId}, Quantity {Quantity}",
            msg.OrderId, msg.ProductId, msg.Quantity);

        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "[COMPENSATION] Duplicate ReleaseInventory message for Order {OrderId} (key: {Key}). Re-publishing release completion.",
                msg.OrderId, key);

            await context.Publish(new InventoryReleasedEvent
            {
                OrderId = msg.OrderId,
                ProductId = msg.ProductId,
                Quantity = msg.Quantity
            });

            return;
        }

        await _mediator.Send(new ReleaseStockCommand(
            msg.OrderId,
            msg.ProductId,
            msg.Quantity,
            key), context.CancellationToken);

        _logger.LogInformation(
            "[COMPENSATION] Inventory released for Order {OrderId}. " +
            "Product {ProductId}, Quantity {Quantity} restored. " +
            "This is a compensating transaction triggered by a downstream failure.",
            msg.OrderId, msg.ProductId, msg.Quantity);

        await context.Publish(new InventoryReleasedEvent
        {
            OrderId = msg.OrderId,
            ProductId = msg.ProductId,
            Quantity = msg.Quantity
        });
    }
}
