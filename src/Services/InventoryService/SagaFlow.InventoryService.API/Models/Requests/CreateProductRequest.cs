using System.ComponentModel.DataAnnotations;

namespace SagaFlow.InventoryService.API.Models.Requests;

public sealed class CreateProductRequest
{
        [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

        [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

        [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Initial stock cannot be negative.")]
    public int InitialStock { get; set; }
}
