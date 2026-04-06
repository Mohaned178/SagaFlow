using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Application.Sagas.Events;
using SagaFlow.OrderService.Domain.Enums;

namespace SagaFlow.OrderService.Application.Sagas;

public sealed class OrderStateMachine : MassTransitStateMachine<OrderSagaState>
{
    private readonly ILogger<OrderStateMachine> _logger;

    public OrderStateMachine(ILogger<OrderStateMachine> logger)
    {
        _logger = logger;

        InstanceState(x => x.CurrentState);

        Event(() => OrderPlaced, x =>
        {
            x.CorrelateById(ctx => ctx.Message.OrderId);
            x.SelectId(ctx => ctx.Message.OrderId);
        });
        Event(() => InventoryReserved, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => InventoryReservationFailed, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentProcessed, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => PaymentFailed, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => ShipmentCreated, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => ShipmentFailed, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => ShipmentCancelled, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => OrderCancellationRequested, x =>
        {
            x.CorrelateById(ctx => ctx.Message.OrderId);
            x.SelectId(ctx => ctx.Message.OrderId);
        });
        Event(() => PaymentRefunded, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => InventoryReleased, x => x.CorrelateById(ctx => ctx.Message.OrderId));

        Initially(
            When(OrderCancellationRequested)
                .Then(context =>
                {
                    context.Saga.CreatedAt = DateTime.UtcNow;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                    context.Saga.CancellationRequested = true;
                    context.Saga.FailureReason = "Order was cancelled before saga processing started.";
                })
                .TransitionTo(Cancelled)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    "Initial",
                    nameof(Cancelled),
                    nameof(OrderCancellationRequested),
                    orderState: OrderState.Cancelled,
                    failureReason: context.Saga.FailureReason,
                    context.Saga.FailureReason)),
            When(OrderPlaced)
                .Then(context =>
                {
                    context.Saga.CustomerId = context.Message.CustomerId;
                    context.Saga.ProductId = context.Message.ProductId;
                    context.Saga.Quantity = context.Message.Quantity;
                    context.Saga.Amount = context.Message.Amount;
                    context.Saga.ShippingAddress = context.Message.ShippingAddress;
                    context.Saga.CancellationRequested = false;
                    context.Saga.CreatedAt = DateTime.UtcNow;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(Pending)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    "Initial",
                    nameof(Pending),
                    nameof(OrderPlacedEvent),
                    orderState: OrderState.Pending,
                    failureReason: null,
                    "Order placed successfully; dispatching ReserveInventoryCommand."))
                .Publish(context => new ReserveInventoryCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    ProductId = context.Saga.ProductId,
                    Quantity = context.Saga.Quantity
                }));

        During(Pending,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .Then(context =>
                {
                    context.Saga.CancellationRequested = true;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(Pending),
                    true,
                    "Cancellation requested while waiting for inventory reservation to complete.")),
            When(InventoryReserved)
                .IfElse(context => context.Saga.CancellationRequested,
                    cancelled => cancelled
                        .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                        .TransitionTo(ReleasingInventory)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(Pending),
                            nameof(ReleasingInventory),
                            nameof(InventoryReservedEvent),
                            orderState: OrderState.InventoryReserved,
                            failureReason: null,
                            "Inventory reserved after a manual cancellation request; releasing inventory instead of continuing."))
                        .Publish(context => new ReleaseInventoryCommand
                        {
                            OrderId = context.Saga.CorrelationId,
                            ProductId = context.Saga.ProductId,
                            Quantity = context.Saga.Quantity
                        }),
                    proceed => proceed
                        .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                        .TransitionTo(ProcessingPayment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(Pending),
                            nameof(ProcessingPayment),
                            nameof(InventoryReservedEvent),
                            orderState: OrderState.InventoryReserved,
                            failureReason: null,
                            "Inventory reserved successfully; dispatching ProcessPaymentCommand."))
                        .Publish(context => new ProcessPaymentCommand
                        {
                            OrderId = context.Saga.CorrelationId,
                            Amount = context.Saga.Amount,
                            CustomerId = context.Saga.CustomerId
                        })),
            When(InventoryReservationFailed)
                .Then(context =>
                {
                    context.Saga.FailureReason = context.Message.Reason;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(Cancelled)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(Pending),
                    nameof(Cancelled),
                    nameof(InventoryReservationFailedEvent),
                    orderState: OrderState.Cancelled,
                    failureReason: context.Message.Reason,
                    context.Message.Reason,
                    isSuccess: false)));

        During(ProcessingPayment,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .Then(context =>
                {
                    context.Saga.CancellationRequested = true;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(ProcessingPayment),
                    true,
                    "Cancellation requested while waiting for payment processing to complete.")),
            When(PaymentProcessed)
                .Then(context =>
                {
                    context.Saga.TransactionId = context.Message.TransactionId;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .IfElse(context => context.Saga.CancellationRequested,
                    cancelled => cancelled
                        .TransitionTo(RefundingPayment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(ProcessingPayment),
                            nameof(RefundingPayment),
                            nameof(PaymentProcessedEvent),
                            orderState: OrderState.PaymentProcessed,
                            failureReason: null,
                            "Payment succeeded after a manual cancellation request; refunding payment instead of continuing."))
                        .Publish(context => new RefundPaymentCommand
                        {
                            OrderId = context.Saga.CorrelationId,
                            Amount = context.Saga.Amount
                        }),
                    proceed => proceed
                        .TransitionTo(CreatingShipment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(ProcessingPayment),
                            nameof(CreatingShipment),
                            nameof(PaymentProcessedEvent),
                            orderState: OrderState.PaymentProcessed,
                            failureReason: null,
                            "Payment processed successfully; dispatching CreateShipmentCommand."))
                        .Publish(context => new CreateShipmentCommand
                        {
                            OrderId = context.Saga.CorrelationId,
                            CustomerId = context.Saga.CustomerId,
                            Address = context.Saga.ShippingAddress
                        })),
            When(PaymentFailed)
                .Then(context =>
                {
                    context.Saga.FailureReason = context.Message.Reason;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(ReleasingInventory)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(ProcessingPayment),
                    nameof(ReleasingInventory),
                    nameof(PaymentFailedEvent),
                    orderState: null,
                    failureReason: context.Message.Reason,
                    context.Message.Reason,
                    isSuccess: false))
                .Publish(context => new ReleaseInventoryCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    ProductId = context.Saga.ProductId,
                    Quantity = context.Saga.Quantity
                }));

        During(CreatingShipment,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .Then(context =>
                {
                    context.Saga.CancellationRequested = true;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(CreatingShipment),
                    true,
                    "Cancellation requested while waiting for shipment creation to complete.")),
            When(ShipmentCreated)
                .Then(context =>
                {
                    context.Saga.TrackingNumber = context.Message.TrackingNumber;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .IfElse(context => context.Saga.CancellationRequested,
                    cancelled => cancelled
                        .TransitionTo(CancellingShipment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(CreatingShipment),
                            nameof(CancellingShipment),
                            nameof(ShipmentCreatedEvent),
                            orderState: null,
                            failureReason: null,
                            "Shipment was created after a manual cancellation request; cancelling shipment before refunding payment."))
                        .Publish(context => new CancelShipmentCommand
                        {
                            OrderId = context.Saga.CorrelationId
                        }),
                    proceed => proceed
                        .TransitionTo(Completed)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(CreatingShipment),
                            nameof(Completed),
                            nameof(ShipmentCreatedEvent),
                            orderState: OrderState.Completed,
                            failureReason: null,
                            $"Shipment created successfully with tracking number '{context.Message.TrackingNumber}'."))),
            When(ShipmentFailed)
                .Then(context =>
                {
                    context.Saga.FailureReason = context.Message.Reason;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(RefundingPayment)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(CreatingShipment),
                    nameof(RefundingPayment),
                    nameof(ShipmentFailedEvent),
                    orderState: null,
                    failureReason: context.Message.Reason,
                    context.Message.Reason,
                    isSuccess: false))
                .Publish(context => new RefundPaymentCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    Amount = context.Saga.Amount
                }));

        During(CancellingShipment,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(CancellingShipment),
                    true,
                    "Cancellation request ignored because shipment cancellation is already in progress.")),
            When(ShipmentCancelled)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .TransitionTo(RefundingPayment)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(CancellingShipment),
                    nameof(RefundingPayment),
                    nameof(ShipmentCancelledEvent),
                    orderState: null,
                    failureReason: null,
                    "Shipment cancellation confirmed; refunding payment next."))
                .Publish(context => new RefundPaymentCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    Amount = context.Saga.Amount
                }));

        During(RefundingPayment,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(RefundingPayment),
                    true,
                    "Cancellation request ignored because compensation is already in progress.")),
            When(PaymentRefunded)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .TransitionTo(ReleasingInventory)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(RefundingPayment),
                    nameof(ReleasingInventory),
                    nameof(PaymentRefundedEvent),
                    orderState: null,
                    failureReason: null,
                    "Payment refund confirmed; releasing reserved inventory next."))
                .Publish(context => new ReleaseInventoryCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    ProductId = context.Saga.ProductId,
                    Quantity = context.Saga.Quantity
                }));

        During(ReleasingInventory,
            Ignore(OrderPlaced),
            When(OrderCancellationRequested)
                .ThenAsync(context => PersistEventAsync(
                    context,
                    nameof(OrderCancellationRequested),
                    nameof(ReleasingInventory),
                    true,
                    "Cancellation request ignored because compensation is already in progress.")),
            When(InventoryReleased)
                .Then(context =>
                {
                    if (string.IsNullOrWhiteSpace(context.Saga.FailureReason))
                        context.Saga.FailureReason = "Order was cancelled.";

                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(Cancelled)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(ReleasingInventory),
                    nameof(Cancelled),
                    nameof(InventoryReleasedEvent),
                    orderState: OrderState.Cancelled,
                    failureReason: context.Saga.FailureReason,
                    context.Saga.FailureReason)));

        During(Completed,
            Ignore(OrderPlaced),
            Ignore(InventoryReserved),
            Ignore(InventoryReservationFailed),
            Ignore(PaymentProcessed),
            Ignore(PaymentFailed),
            Ignore(ShipmentCreated),
            Ignore(ShipmentFailed),
            Ignore(ShipmentCancelled),
            Ignore(OrderCancellationRequested),
            Ignore(PaymentRefunded),
            Ignore(InventoryReleased));

        During(Cancelled,
            Ignore(OrderPlaced),
            Ignore(InventoryReserved),
            Ignore(InventoryReservationFailed),
            Ignore(PaymentProcessed),
            Ignore(PaymentFailed),
            Ignore(ShipmentCreated),
            Ignore(ShipmentFailed),
            Ignore(ShipmentCancelled),
            Ignore(OrderCancellationRequested),
            Ignore(PaymentRefunded),
            Ignore(InventoryReleased));
    }

    public State Pending { get; private set; } = null!;
    public State ProcessingPayment { get; private set; } = null!;
    public State CreatingShipment { get; private set; } = null!;
    public State CancellingShipment { get; private set; } = null!;
    public State RefundingPayment { get; private set; } = null!;
    public State ReleasingInventory { get; private set; } = null!;
    public State Completed { get; private set; } = null!;
    public State Cancelled { get; private set; } = null!;

    public Event<OrderPlacedEvent> OrderPlaced { get; private set; } = null!;
    public Event<InventoryReservedEvent> InventoryReserved { get; private set; } = null!;
    public Event<InventoryReservationFailedEvent> InventoryReservationFailed { get; private set; } = null!;
    public Event<PaymentProcessedEvent> PaymentProcessed { get; private set; } = null!;
    public Event<PaymentFailedEvent> PaymentFailed { get; private set; } = null!;
    public Event<ShipmentCreatedEvent> ShipmentCreated { get; private set; } = null!;
    public Event<ShipmentFailedEvent> ShipmentFailed { get; private set; } = null!;
    public Event<ShipmentCancelledEvent> ShipmentCancelled { get; private set; } = null!;
    public Event<OrderCancellationRequested> OrderCancellationRequested { get; private set; } = null!;
    public Event<PaymentRefundedEvent> PaymentRefunded { get; private set; } = null!;
    public Event<InventoryReleasedEvent> InventoryReleased { get; private set; } = null!;

    private async Task PersistTransitionAsync<T>(
        BehaviorContext<OrderSagaState, T> context,
        string previousState,
        string newState,
        string eventName,
        OrderState? orderState,
        string? failureReason,
        string? details,
        bool isSuccess = true)
        where T : class
    {
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = context.Saga.CorrelationId
        });

        context.Saga.UpdatedAt = DateTime.UtcNow;
        var persistence = GetPersistence(context);
        await persistence.RecordTransitionAsync(
            context.Saga.CorrelationId,
            eventName,
            previousState,
            newState,
            isSuccess,
            orderState,
            failureReason,
            details,
            context.CancellationToken);

        _logger.LogInformation(
            "Order {OrderId} transitioned {PreviousState} -> {NewState} via {Event}",
            context.Saga.CorrelationId,
            previousState,
            newState,
            eventName);
    }

    private async Task PersistEventAsync<T>(
        BehaviorContext<OrderSagaState, T> context,
        string eventName,
        string currentState,
        bool isSuccess,
        string? details)
        where T : class
    {
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = context.Saga.CorrelationId
        });

        var persistence = GetPersistence(context);
        await persistence.RecordEventAsync(
            context.Saga.CorrelationId,
            eventName,
            currentState,
            isSuccess,
            details,
            context.CancellationToken);
    }

    private static IOrderSagaPersistence GetPersistence<T>(BehaviorContext<OrderSagaState, T> context)
        where T : class
    {
        var consumeContext = context.GetPayload<ConsumeContext>();
        return consumeContext.GetServiceOrCreateInstance<IOrderSagaPersistence>();
    }
}
