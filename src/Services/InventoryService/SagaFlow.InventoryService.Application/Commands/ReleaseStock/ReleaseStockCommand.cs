using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.ReleaseStock;

public record ReleaseStockCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string IdempotencyKey) : IRequest;
