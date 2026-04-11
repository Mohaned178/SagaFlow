namespace SagaFlow.InventoryService.Application.DTOs;

public record ProductDto(
    Guid Id,
    string Name,
    decimal Price,
    int StockQuantity,
    DateTime CreatedAt,
    DateTime UpdatedAt);
