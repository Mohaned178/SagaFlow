using System.ComponentModel.DataAnnotations;

namespace SagaFlow.OrderService.API.Models.Requests;

public sealed class PlaceOrderRequest
{
    /// <example>customer-42</example>
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerId { get; set; } = string.Empty;

    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [Required]
    public Guid ProductId { get; set; }

    /// <example>2</example>
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

    /// <example>199.99</example>
    [Required]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    /// <example>123 Main Street, New York, NY 10001</example>
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string ShippingAddress { get; set; } = string.Empty;
}
