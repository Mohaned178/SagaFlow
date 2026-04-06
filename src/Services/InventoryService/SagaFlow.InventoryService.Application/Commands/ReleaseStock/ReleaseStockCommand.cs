using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.ReleaseStock;

/// <summary>
/// Internal command used by <see cref="Consumers.ReleaseInventoryConsumer"/>.
/// Compensating action — restores stock that was previously reserved.
/// </summary>
public record ReleaseStockCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity,
    string IdempotencyKey) : IRequest;
