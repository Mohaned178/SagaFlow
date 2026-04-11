namespace SagaFlow.PaymentService.API.Models.Responses;

public sealed record SimulateFailureResponse(
    bool ShouldFail,
    string Message);
