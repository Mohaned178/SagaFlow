namespace SagaFlow.OrderService.API.Models.Responses;

public sealed record CancelOrderResponse(
    Guid OrderId,
    string Message);
