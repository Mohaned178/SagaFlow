using System.ComponentModel.DataAnnotations;

namespace SagaFlow.ShippingService.API.Models.Requests;

/// <summary>
/// Request body for POST /api/shipments/simulate-failure.
/// Controls whether the next CreateShipment command will be deliberately failed.
/// </summary>
public sealed class SimulateFailureRequest
{
    /// <summary>
    /// Set to <c>true</c> to make the next CreateShipmentConsumer invocation publish
    /// <c>ShipmentFailedEvent</c>, triggering the Saga's 2-step compensation chain:
    /// RefundPayment → ReleaseInventory → Cancel.
    /// Set to <c>false</c> to restore normal operation.
    /// </summary>
    /// <example>true</example>
    [Required]
    public bool ShouldFail { get; set; }
}
