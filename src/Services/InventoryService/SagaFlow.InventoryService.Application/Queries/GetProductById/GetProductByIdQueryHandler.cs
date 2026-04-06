using MediatR;
using SagaFlow.InventoryService.Application.DTOs;
using SagaFlow.InventoryService.Domain.Repositories;

namespace SagaFlow.InventoryService.Application.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly IProductRepository _products;

    public GetProductByIdQueryHandler(IProductRepository products)
    {
        _products = products;
    }

    public async Task<ProductDto?> Handle(
        GetProductByIdQuery request,
        CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(request.ProductId, cancellationToken);

        if (product is null)
            return null;

        return new ProductDto(
            product.Id,
            product.Name,
            product.Price,
            product.StockQuantity,
            product.CreatedAt,
            product.UpdatedAt);
    }
}
