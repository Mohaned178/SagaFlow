namespace SagaFlow.InventoryService.Application.DTOs;

/// <summary>Read model returned by all API endpoints and query handlers.</summary>
public record ProductDto(
    Guid Id,
    string Name,
    decimal Price,
    int StockQuantity,
    DateTime CreatedAt,
    DateTime UpdatedAt);
