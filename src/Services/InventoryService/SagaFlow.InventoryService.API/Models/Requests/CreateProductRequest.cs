using System.ComponentModel.DataAnnotations;

namespace SagaFlow.InventoryService.API.Models.Requests;

/// <summary>Request body for POST /api/products.</summary>
public sealed class CreateProductRequest
{
    /// <example>Wireless Headphones</example>
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    /// <example>79.99</example>
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    /// <example>250</example>
    [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Initial stock cannot be negative.")]
    public int InitialStock { get; set; }
}
