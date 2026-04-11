using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.ReserveStock;

public record ReserveStockCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string IdempotencyKey) : IRequest;
