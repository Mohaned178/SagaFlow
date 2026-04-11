using System.ComponentModel.DataAnnotations;

namespace SagaFlow.InventoryService.API.Models.Requests;

public sealed class AdjustStockRequest
{
        [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int NewQuantity { get; set; }
}
