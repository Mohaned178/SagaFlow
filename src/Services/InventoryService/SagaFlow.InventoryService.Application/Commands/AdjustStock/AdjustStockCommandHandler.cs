using MediatR;
using SagaFlow.InventoryService.Domain.Exceptions;
using SagaFlow.InventoryService.Domain.Repositories;

namespace SagaFlow.InventoryService.Application.Commands.AdjustStock;

public sealed class AdjustStockCommandHandler : IRequestHandler<AdjustStockCommand>
{
    private readonly IProductRepository _products;

    public AdjustStockCommandHandler(IProductRepository products)
    {
        _products = products;
    }

    public async Task Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new ProductNotFoundException(request.ProductId);

        product.SetStock(request.NewQuantity);
        await _products.SaveChangesAsync(cancellationToken);
    }
}
