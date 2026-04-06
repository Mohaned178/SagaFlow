using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Application.Sagas;
using SagaFlow.OrderService.Application.Sagas.Events;
using Xunit;

namespace SagaFlow.OrderService.Tests.Sagas;

public sealed class OrderStateMachineTests
{
    [Fact]
    public async Task OrderPlaced_PublishesReserveInventory_AndEntersPending()
    {
        await using var provider = BuildProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var sagaHarness = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderSagaState>();
            var orderId = Guid.NewGuid();

            await harness.Bus.Publish(new OrderPlacedEvent
            {
                OrderId = orderId,
                CustomerId = "customer-42",
                ProductId = Guid.NewGuid(),
                Quantity = 2,
                Amount = 199.99m,
                ShippingAddress = "123 Main Street"
            });

            Assert.True(await harness.Published.Any<ReserveInventoryCommand>());
            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.Pending));
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task ShippingFailure_WaitsForRefundAndInventoryReleaseBeforeCancelling()
    {
        await using var provider = BuildProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var sagaHarness = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderSagaState>();
            var orderId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await PublishHappyPathUntilShipmentAsync(harness.Bus, orderId, productId);

            await harness.Bus.Publish(new ShipmentFailedEvent
            {
                OrderId = orderId,
                Reason = "ShippingFailed"
            });

            Assert.True(await harness.Published.Any<RefundPaymentCommand>());
            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.RefundingPayment));
            Assert.Null(await sagaHarness.Exists(orderId, x => x.Cancelled));

            await harness.Bus.Publish(new PaymentRefundedEvent
            {
                OrderId = orderId,
                TransactionId = "TXN-123"
            });

            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.ReleasingInventory));

            await harness.Bus.Publish(new InventoryReleasedEvent
            {
                OrderId = orderId,
                ProductId = productId,
                Quantity = 2
            });

            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.Cancelled));
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task ManualCancellation_AfterShipmentCreation_CompensatesInStrictReverseOrder()
    {
        await using var provider = BuildProvider();
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var sagaHarness = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderSagaState>();
            var orderId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await harness.Bus.Publish(new OrderPlacedEvent
            {
                OrderId = orderId,
                CustomerId = "customer-42",
                ProductId = productId,
                Quantity = 2,
                Amount = 199.99m,
                ShippingAddress = "123 Main Street"
            });

            await harness.Bus.Publish(new InventoryReservedEvent
            {
                OrderId = orderId,
                ProductId = productId,
                Quantity = 2
            });

            await harness.Bus.Publish(new PaymentProcessedEvent
            {
                OrderId = orderId,
                TransactionId = "TXN-123"
            });

            await harness.Bus.Publish(new OrderCancellationRequested
            {
                OrderId = orderId
            });

            await harness.Bus.Publish(new ShipmentCreatedEvent
            {
                OrderId = orderId,
                TrackingNumber = "TRK-123"
            });

            Assert.True(await harness.Published.Any<CancelShipmentCommand>());
            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.CancellingShipment));

            await harness.Bus.Publish(new ShipmentCancelledEvent
            {
                OrderId = orderId,
                TrackingNumber = "TRK-123"
            });

            Assert.True(await harness.Published.Any<RefundPaymentCommand>());
            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.RefundingPayment));

            await harness.Bus.Publish(new PaymentRefundedEvent
            {
                OrderId = orderId,
                TransactionId = "TXN-123"
            });

            Assert.True(await harness.Published.Any<ReleaseInventoryCommand>());
            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.ReleasingInventory));

            await harness.Bus.Publish(new InventoryReleasedEvent
            {
                OrderId = orderId,
                ProductId = productId,
                Quantity = 2
            });

            Assert.NotNull(await sagaHarness.Exists(orderId, x => x.Cancelled));
        }
        finally
        {
            await harness.Stop();
        }
    }

    private static ServiceProvider BuildProvider()
    {
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IOrderSagaPersistence, NoOpOrderSagaPersistence>()
            .AddMassTransitTestHarness(x =>
            {
                x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
                    .InMemoryRepository();
            })
            .BuildServiceProvider(true);
    }

    private static async Task PublishHappyPathUntilShipmentAsync(IBus bus, Guid orderId, Guid productId)
    {
        await bus.Publish(new OrderPlacedEvent
        {
            OrderId = orderId,
            CustomerId = "customer-42",
            ProductId = productId,
            Quantity = 2,
            Amount = 199.99m,
            ShippingAddress = "123 Main Street"
        });

        await bus.Publish(new InventoryReservedEvent
        {
            OrderId = orderId,
            ProductId = productId,
            Quantity = 2
        });

        await bus.Publish(new PaymentProcessedEvent
        {
            OrderId = orderId,
            TransactionId = "TXN-123"
        });
    }
}
