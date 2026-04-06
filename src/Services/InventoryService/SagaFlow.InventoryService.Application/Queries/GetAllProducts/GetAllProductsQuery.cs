using MediatR;
using SagaFlow.InventoryService.Application.DTOs;

namespace SagaFlow.InventoryService.Application.Queries.GetAllProducts;

public record GetAllProductsQuery : IRequest<IReadOnlyList<ProductDto>>;
