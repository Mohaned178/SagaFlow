using MediatR;
using SagaFlow.InventoryService.Application.DTOs;

namespace SagaFlow.InventoryService.Application.Queries.GetProductById;

public record GetProductByIdQuery(Guid ProductId) : IRequest<ProductDto?>;
