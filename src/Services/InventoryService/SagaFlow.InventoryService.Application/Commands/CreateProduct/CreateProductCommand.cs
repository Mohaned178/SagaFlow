using MediatR;

namespace SagaFlow.InventoryService.Application.Commands.CreateProduct;

public record CreateProductCommand(string Name, decimal Price, int InitialStock) : IRequest<Guid>;
