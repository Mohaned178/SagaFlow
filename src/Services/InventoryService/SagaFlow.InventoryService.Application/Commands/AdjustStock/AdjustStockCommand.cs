using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.AdjustStock;

/// <summary>
/// Manual admin operation to set absolute stock quantity on a product.
/// This is NOT part of the Saga flow — it is used for test setup and operational corrections.
/// </summary>
public record AdjustStockCommand(Guid ProductId, int NewQuantity) : IRequest;
