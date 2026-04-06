namespace SagaFlow.OrderService.Domain.Enums;

public enum OrderState
{
    Pending = 0,
    InventoryReserved = 1,
    PaymentProcessed = 2,
    Completed = 3,
    Cancelled = 4
}
