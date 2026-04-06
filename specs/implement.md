# SagaFlow — Implementation Guide

## How to Use This Document

This guide provides the exact implementation steps for each phase. Follow the phases in order. Do not skip phases. Each phase builds on the previous one.

---

## Phase 0: Bootstrap

### Step 1: Create Solution
```bash
mkdir SagaFlow && cd SagaFlow
dotnet new sln -n SagaFlow

# Contracts (shared)
dotnet new classlib -n SagaFlow.Contracts -o src/Shared/SagaFlow.Contracts

# Order Service
dotnet new classlib  -n SagaFlow.OrderService.Domain        -o src/Services/OrderService/SagaFlow.OrderService.Domain
dotnet new classlib  -n SagaFlow.OrderService.Application   -o src/Services/OrderService/SagaFlow.OrderService.Application
dotnet new classlib  -n SagaFlow.OrderService.Infrastructure -o src/Services/OrderService/SagaFlow.OrderService.Infrastructure
dotnet new webapi    -n SagaFlow.OrderService.API            -o src/Services/OrderService/SagaFlow.OrderService.API

# Repeat for Inventory, Payment, Shipping services

# Add all to solution
dotnet sln add **/*.csproj
```

### Step 2: NuGet Packages Per Project

**All API projects:**
```bash
dotnet add package MassTransit.AspNetCore
dotnet add package MassTransit.RabbitMQ
dotnet add package MassTransit.EntityFrameworkCore
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package MediatR
dotnet add package MediatR.Extensions.Microsoft.DependencyInjection
dotnet add package Serilog.AspNetCore
dotnet add package Swashbuckle.AspNetCore
```

**OrderService.Application only (Saga):**
```bash
dotnet add package MassTransit
```

---

## Phase 1: Contracts

### Message Contract Pattern
```csharp
// All contracts are simple records — no logic, no dependencies
namespace SagaFlow.Contracts.Commands;

public record ReserveInventoryCommand
{
    public Guid OrderId { get; init; }
    public Guid ProductId { get; init; }
    public int Quantity { get; init; }
}
```

Follow this pattern for all 13 contracts defined in analyze.md.

---

## Phase 2: Consumer Services (Inventory, Payment, Shipping)

### Consumer Pattern (same for all 3 services)
```csharp
public class ReserveInventoryConsumer : IConsumer<ReserveInventoryCommand>
{
    private readonly IMediator _mediator;
    private readonly ILogger<ReserveInventoryConsumer> _logger;

    public async Task Consume(ConsumeContext<ReserveInventoryCommand> context)
    {
        var msg = context.Message;
        _logger.LogInformation("Reserving inventory for Order {OrderId}", msg.OrderId);

        // 1. Idempotency check
        // 2. Business logic via MediatR
        // 3. Publish result event

        try
        {
            await _mediator.Send(new ReserveInventoryCommand { ... });
            await context.Publish(new InventoryReservedEvent { OrderId = msg.OrderId, ... });
        }
        catch (InsufficientStockException ex)
        {
            await context.Publish(new InventoryReservationFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = ex.Message
            });
        }
    }
}
```

### Idempotency Pattern
```csharp
// In each Consumer, before processing:
var key = $"{message.OrderId}:ReserveInventory";
var exists = await _dbContext.IdempotencyRecords
    .AnyAsync(r => r.Key == key);

if (exists)
{
    _logger.LogWarning("Duplicate message detected for key {Key}, skipping", key);
    // Re-publish the success event (safe to repeat)
    await context.Publish(new InventoryReservedEvent { ... });
    return;
}

// Process...

// After processing:
_dbContext.IdempotencyRecords.Add(new IdempotencyRecord { Key = key, ProcessedAt = DateTime.UtcNow });
await _dbContext.SaveChangesAsync();
```

---

## Phase 3: Saga State Machine

### OrderStateMachine Skeleton
```csharp
public class OrderStateMachine : MassTransitStateMachine<OrderSagaState>
{
    // States
    public State ReservingInventory { get; private set; }
    public State ProcessingPayment { get; private set; }
    public State CreatingShipment { get; private set; }
    public State ReleasingInventory { get; private set; }
    public State RefundingPayment { get; private set; }
    public State Completed { get; private set; }
    public State Cancelled { get; private set; }

    // Events
    public Event<OrderPlacedEvent> OrderPlaced { get; private set; }
    public Event<InventoryReservedEvent> InventoryReserved { get; private set; }
    public Event<InventoryReservationFailedEvent> InventoryReservationFailed { get; private set; }
    public Event<PaymentProcessedEvent> PaymentProcessed { get; private set; }
    public Event<PaymentFailedEvent> PaymentFailed { get; private set; }
    public Event<ShipmentCreatedEvent> ShipmentCreated { get; private set; }
    public Event<ShipmentFailedEvent> ShipmentFailed { get; private set; }

    public OrderStateMachine()
    {
        InstanceState(x => x.CurrentState);

        // Correlate all events by OrderId
        Event(() => OrderPlaced, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => InventoryReserved, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        // ... same for all events

        // Happy Path
        Initially(
            When(OrderPlaced)
                .Then(ctx => {
                    ctx.Saga.ProductId = ctx.Message.ProductId;
                    ctx.Saga.Quantity = ctx.Message.Quantity;
                    ctx.Saga.Amount = ctx.Message.Amount;
                    ctx.Saga.CustomerId = ctx.Message.CustomerId;
                    ctx.Saga.CreatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<ReserveInventoryCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.ProductId,
                    ctx.Saga.Quantity
                }))
                .TransitionTo(ReservingInventory)
        );

        During(ReservingInventory,
            When(InventoryReserved)
                .PublishAsync(ctx => ctx.Init<ProcessPaymentCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.Amount,
                    ctx.Saga.CustomerId
                }))
                .TransitionTo(ProcessingPayment),

            When(InventoryReservationFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .TransitionTo(Cancelled)
                .Finalize()
        );

        During(ProcessingPayment,
            When(PaymentProcessed)
                .PublishAsync(ctx => ctx.Init<CreateShipmentCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.CustomerId
                }))
                .TransitionTo(CreatingShipment),

            When(PaymentFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .PublishAsync(ctx => ctx.Init<ReleaseInventoryCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.ProductId,
                    ctx.Saga.Quantity
                }))
                .TransitionTo(ReleasingInventory)
        );

        During(CreatingShipment,
            When(ShipmentCreated)
                .Then(ctx => ctx.Saga.TrackingNumber = ctx.Message.TrackingNumber)
                .TransitionTo(Completed)
                .Finalize(),

            When(ShipmentFailed)
                .Then(ctx => ctx.Saga.FailureReason = ctx.Message.Reason)
                .PublishAsync(ctx => ctx.Init<RefundPaymentCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.Amount
                }))
                .TransitionTo(RefundingPayment)
        );

        // Compensation chains
        During(ReleasingInventory,
            When(InventoryReserved)   // inventory confirmed released
                .TransitionTo(Cancelled)
                .Finalize()
        );

        During(RefundingPayment,
            When(PaymentProcessed)   // refund confirmed
                .PublishAsync(ctx => ctx.Init<ReleaseInventoryCommand>(new {
                    OrderId = ctx.Saga.CorrelationId,
                    ctx.Saga.ProductId,
                    ctx.Saga.Quantity
                }))
                .TransitionTo(ReleasingInventory)
        );

        SetCompletedWhenFinalized();
    }
}
```

---

## Phase 4: MassTransit Registration

### In each service's Program.cs:
```csharp
builder.Services.AddMassTransit(x =>
{
    // Register consumers
    x.AddConsumer<ReserveInventoryConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();

    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMQ:Host"], h =>
        {
            h.Username(builder.Configuration["RabbitMQ:Username"]);
            h.Password(builder.Configuration["RabbitMQ:Password"]);
        });

        cfg.ConfigureEndpoints(ctx);
    });
});

// In OrderService only — add Saga
builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.AddDbContext<DbContext, OrderDbContext>((provider, optionsBuilder) =>
            {
                optionsBuilder.UseSqlServer(connectionString);
            });
        });
    // ...
});
```

---

## Phase 5: Docker Compose

```yaml
version: '3.8'

services:
  rabbitmq:
    image: rabbitmq:management
    ports:
      - "5672:5672"
      - "15672:15672"
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

  sqlserver:
    image: mcr.microsoft.com/mssql/server:latest
    ports:
      - "1433:1433"
    environment:
      SA_PASSWORD: "SagaFlow@123"
      ACCEPT_EULA: "Y"
    healthcheck:
      test: /opt/mssql-tools/bin/sqlcmd -S localhost -U SA -P "SagaFlow@123" -Q "SELECT 1"
      interval: 10s
      timeout: 5s
      retries: 5

  order-service:
    build:
      context: .
      dockerfile: src/Services/OrderService/SagaFlow.OrderService.API/Dockerfile
    ports:
      - "5001:8080"
    depends_on:
      rabbitmq:
        condition: service_healthy
      sqlserver:
        condition: service_healthy
    environment:
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=SagaFlow.Orders;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: guest
      RabbitMQ__Password: guest

  # Repeat for inventory-service (:5002), payment-service (:5003), shipping-service (:5004)
```

---

## Startup Migration Pattern

In each service's `Program.cs`, auto-migrate on startup:
```csharp
using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<YourDbContext>();
await db.Database.MigrateAsync();
```

This ensures migrations run automatically when containers start.
