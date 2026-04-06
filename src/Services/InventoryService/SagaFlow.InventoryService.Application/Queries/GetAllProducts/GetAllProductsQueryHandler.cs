using MediatR;
using SagaFlow.InventoryService.Application.DTOs;
using SagaFlow.InventoryService.Domain.Repositories;

namespace SagaFlow.InventoryService.Application.Queries.GetAllProducts;

public sealed class GetAllProductsQueryHandler : IRequestHandler<GetAllProductsQuery, IReadOnlyList<ProductDto>>
{
    private readonly IProductRepository _products;

    public GetAllProductsQueryHandler(IProductRepository products)
    {
        _products = products;
    }

    public async Task<IReadOnlyList<ProductDto>> Handle(
        GetAllProductsQuery request,
        CancellationToken cancellationToken)
    {
        var products = await _products.GetAllAsync(cancellationToken);

        return products
            .Select(p => new ProductDto(p.Id, p.Name, p.Price, p.StockQuantity, p.CreatedAt, p.UpdatedAt))
            .ToList()
            .AsReadOnly();
    }
}
