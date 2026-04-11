namespace SagaFlow.ShippingService.API.Models.Responses;

public sealed record SimulateFailureResponse(
    bool ShouldFail,
    string Message);
