using System.ComponentModel.DataAnnotations;

namespace SagaFlow.OrderService.API.Models.Requests;

public sealed class PlaceOrderRequest
{
        [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerId { get; set; } = string.Empty;

        [Required]
    public Guid ProductId { get; set; }

        [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

        [Required]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

        [Required]
    [StringLength(500, MinimumLength = 1)]
    public string ShippingAddress { get; set; } = string.Empty;
}
