using MediatR;
using SagaFlow.InventoryService.Application.Common.Interfaces;
using SagaFlow.InventoryService.Domain.Exceptions;
using SagaFlow.InventoryService.Domain.Repositories;

namespace SagaFlow.InventoryService.Application.Commands.ReleaseStock;

public sealed class ReleaseStockCommandHandler : IRequestHandler<ReleaseStockCommand>
{
    private readonly IProductRepository _products;
    private readonly IIdempotencyRepository _idempotency;

    public ReleaseStockCommandHandler(
        IProductRepository products,
        IIdempotencyRepository idempotency)
    {
        _products = products;
        _idempotency = idempotency;
    }

    public async Task Handle(ReleaseStockCommand request, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new ProductNotFoundException(request.ProductId);

        product.ReleaseStock(request.Quantity);

        await _idempotency.StageAsync(request.IdempotencyKey, cancellationToken);
        await _products.SaveChangesAsync(cancellationToken);
    }
}
