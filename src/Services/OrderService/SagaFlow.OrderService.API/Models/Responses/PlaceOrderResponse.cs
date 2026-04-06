namespace SagaFlow.OrderService.API.Models.Responses;

public sealed record PlaceOrderResponse(
    Guid OrderId,
    string State,
    string CurrentSagaState);
