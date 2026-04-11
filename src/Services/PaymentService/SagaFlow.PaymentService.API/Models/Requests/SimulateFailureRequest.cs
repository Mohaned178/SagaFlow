using System.ComponentModel.DataAnnotations;

namespace SagaFlow.PaymentService.API.Models.Requests;

public sealed class SimulateFailureRequest
{
        [Required]
    public bool ShouldFail { get; set; }
}
