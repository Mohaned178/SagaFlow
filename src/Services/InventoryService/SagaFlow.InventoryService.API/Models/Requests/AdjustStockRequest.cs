using System.ComponentModel.DataAnnotations;

namespace SagaFlow.InventoryService.API.Models.Requests;

/// <summary>Request body for PUT /api/products/{id}/stock.</summary>
public sealed class AdjustStockRequest
{
    /// <summary>The new absolute stock quantity to set for this product.</summary>
    /// <example>500</example>
    [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int NewQuantity { get; set; }
}
