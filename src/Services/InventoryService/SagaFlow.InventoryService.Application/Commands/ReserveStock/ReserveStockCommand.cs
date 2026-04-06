using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.ReserveStock;

/// <summary>
/// Internal command used by <see cref="Consumers.ReserveInventoryConsumer"/>.
/// Reserves stock for an order AND stages the idempotency record atomically.
/// </summary>
public record ReserveStockCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string IdempotencyKey) : IRequest;
