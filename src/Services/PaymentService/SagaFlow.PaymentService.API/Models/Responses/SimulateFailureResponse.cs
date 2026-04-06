namespace SagaFlow.PaymentService.API.Models.Responses;

/// <summary>Response body returned by POST /api/payments/simulate-failure.</summary>
public sealed record SimulateFailureResponse(
    bool ShouldFail,
    string Message);
