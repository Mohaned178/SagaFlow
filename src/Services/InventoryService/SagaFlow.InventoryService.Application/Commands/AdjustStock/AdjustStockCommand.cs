using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.AdjustStock;

public record AdjustStockCommand(Guid ProductId, int NewQuantity) : IRequest;
