namespace SagaFlow.ShippingService.API.Models.Responses;

/// <summary>Response body returned by POST /api/shipments/simulate-failure.</summary>
public sealed record SimulateFailureResponse(
    bool ShouldFail,
    string Message);
