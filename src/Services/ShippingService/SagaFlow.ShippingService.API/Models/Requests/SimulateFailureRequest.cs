using System.ComponentModel.DataAnnotations;

namespace SagaFlow.ShippingService.API.Models.Requests;

public sealed class SimulateFailureRequest
{
        [Required]
    public bool ShouldFail { get; set; }
}
