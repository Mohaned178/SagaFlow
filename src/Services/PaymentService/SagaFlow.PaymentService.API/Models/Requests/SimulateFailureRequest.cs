using System.ComponentModel.DataAnnotations;

namespace SagaFlow.PaymentService.API.Models.Requests;

/// <summary>
/// Request body for POST /api/payments/simulate-failure.
/// Controls whether the next ProcessPayment command will be deliberately failed.
/// </summary>
public sealed class SimulateFailureRequest
{
    /// <summary>
    /// Set to <c>true</c> to make the next ProcessPaymentConsumer invocation publish
    /// <c>PaymentFailedEvent</c>, triggering the Saga compensation path.
    /// Set to <c>false</c> to restore normal operation.
    /// </summary>
    /// <example>true</example>
    [Required]
    public bool ShouldFail { get; set; }
}
