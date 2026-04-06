# Phase 6 Changed Files Dump

## F:\Sagaflow\README.md
```text
# SagaFlow

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-0F6CBD?style=for-the-badge)
![MassTransit](https://img.shields.io/badge/MassTransit-RabbitMQ-orange?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?style=for-the-badge)
![Serilog](https://img.shields.io/badge/Serilog-Structured_Logging-3A3A3A?style=for-the-badge)
![Docker Compose](https://img.shields.io/badge/Docker_Compose-Local_Orchestration-2496ED?style=for-the-badge)

SagaFlow is a distributed systems demo that implements the Saga pattern with orchestration. It shows how a central `OrderService` can coordinate inventory reservation, payment processing, shipping creation, and rollback/compensation across multiple services without relying on distributed transactions.

## Problem Statement

When an order spans multiple services, each service owns its own database and transaction boundary. A single ACID transaction across Inventory, Payment, Shipping, and Order is not realistic in a microservice architecture. SagaFlow demonstrates how to:

- keep each service autonomous
- coordinate long-running workflows through messages
- recover cleanly when a downstream step fails
- make the full flow observable through logs, Swagger, and health endpoints

## Architecture

The solution contains four vertical slices under `src/Services`:

- `OrderService`: saga orchestrator and order API
- `InventoryService`: product catalog and stock reservation
- `PaymentService`: payment processing and refund compensation
- `ShippingService`: shipment creation and shipment cancellation compensation

Each service follows the same structure:

- `*.API`
- `*.Application`
- `*.Domain`
- `*.Infrastructure`

Shared commands and events live in `src/Shared/SagaFlow.Contracts`.

### ASCII Architecture Diagram

```text
                            +----------------------+
                            |      Swagger UI      |
                            |  5001 5002 5003 5004 |
                            +----------+-----------+
                                       |
       +-------------------------------+--------------------------------+
       |                               |                                |
       v                               v                                v
+-------------------+       +-------------------+             +-------------------+
|   Order Service   |       | Inventory Service |             | Payment Service   |
|  Saga Orchestrator|       | Products + Stock  |             | Payments + Refund |
|  Orders DB        |       | Inventory DB      |             | Payments DB       |
+---------+---------+       +---------+---------+             +---------+---------+
          |                           ^                                 ^
          |                           |                                 |
          |                           |                                 |
          v                           |                                 |
                    +-----------------------------------+
                    |         RabbitMQ / MassTransit    |
                    | commands, events, retries, DLQ    |
                    +----------------+------------------+
                                     |
                                     v
                         +-------------------------+
                         |    Shipping Service     |
                         | Shipments + Cancellation|
                         | Shipping DB             |
                         +-------------------------+

                    +-----------------------------------+
                    |           SQL Server              |
                    | one database per service          |
                    +-----------------------------------+
```

## Saga Flow

SagaFlow uses orchestration, not choreography. `OrderService` owns the workflow state machine and decides what message to publish next.

### Happy Path

```text
Place Order
  -> OrderService stores Pending order
  -> OrderStateMachine publishes ReserveInventoryCommand
  -> InventoryService reserves stock
  -> InventoryService publishes InventoryReservedEvent
  -> OrderStateMachine publishes ProcessPaymentCommand
  -> PaymentService processes payment
  -> PaymentService publishes PaymentProcessedEvent
  -> OrderStateMachine publishes CreateShipmentCommand
  -> ShippingService creates shipment
  -> ShippingService publishes ShipmentCreatedEvent
  -> OrderStateMachine marks order Completed
```

### Payment Failure Compensation

```text
Place Order
  -> Inventory reserved
  -> Payment fails
  -> OrderStateMachine publishes ReleaseInventoryCommand
  -> InventoryService restores stock
  -> OrderStateMachine marks order Cancelled
```

### Shipping Failure Compensation

```text
Place Order
  -> Inventory reserved
  -> Payment processed
  -> Shipment fails
  -> OrderStateMachine publishes RefundPaymentCommand
  -> PaymentService marks payment Refunded
  -> OrderStateMachine publishes ReleaseInventoryCommand
  -> InventoryService restores stock
  -> OrderStateMachine marks order Cancelled
```

### Manual Cancellation

```text
DELETE /api/orders/{id}
  -> OrderStateMachine evaluates current state
  -> if work already progressed, compensation runs in reverse order
  -> order ends in Cancelled
```

## Observability

- All services use Serilog structured console logging.
- Saga transition logs include the order correlation ID.
- Consumer logs include compensation markers for rollback steps.
- Every API exposes `GET /health`.
- MassTransit creates `_error` queues for failed messages that exhaust retries.

## Quickstart

### Full stack with Docker Compose

From the repository root:

```bash
docker compose up --build
```

Services:

- Order API: `http://localhost:5001`
- Inventory API: `http://localhost:5002`
- Payment API: `http://localhost:5003`
- Shipping API: `http://localhost:5004`
- RabbitMQ Management UI: `http://localhost:15672`

Default infrastructure credentials:

- RabbitMQ: `guest / guest`
- SQL Server SA password: `SagaFlow@123`

What happens on startup:

- SQL Server and RabbitMQ start first
- each service applies EF Core migrations automatically
- MassTransit connects to RabbitMQ and auto-creates queues when consumers/sagas start
- `/health` becomes available on all four APIs

### Infrastructure-only local development

If you want RabbitMQ and SQL Server in Docker but an API running from your IDE or `dotnet run`:

```bash
docker compose up rabbitmq sqlserver
dotnet run --project src/Services/OrderService/SagaFlow.OrderService.API
```

Use the `appsettings.Development.json` values for local service execution against `localhost`.

## Swagger Demo Walkthrough

### 1. Seed Inventory

Open `http://localhost:5002` and call `POST /api/products` with:

```json
{
  "name": "Mechanical Keyboard",
  "price": 129.99,
  "initialStock": 10
}
```

Copy the returned `id` as `productId`.

### 2. Happy Path Order

Open `http://localhost:5001` and call `POST /api/orders`:

```json
{
  "customerId": "customer-001",
  "productId": "REPLACE_WITH_PRODUCT_ID",
  "quantity": 1,
  "amount": 129.99,
  "shippingAddress": "123 Main Street, New York, NY 10001"
}
```

Then verify:

- `GET /api/orders/{id}` in Order Service returns `Completed`
- `GET /api/orders/{id}/history` shows the transition chain
- `GET /api/payments/{orderId}` in Payment Service shows `Processed`
- `GET /api/shipments/{orderId}` in Shipping Service shows a tracking number
- `GET /api/products` in Inventory Service shows stock reduced by 1

### 3. Payment Failure Demo

Open `http://localhost:5003` and call `POST /api/payments/simulate-failure`:

```json
{
  "shouldFail": true
}
```

Place another order from Order Service. Then verify:

- order ends in `Cancelled`
- payment path fails before shipment
- inventory is restored by compensation
- logs clearly show `ReleaseInventory` compensation

Disable the toggle afterward:

```json
{
  "shouldFail": false
}
```

### 4. Shipping Failure Demo

Open `http://localhost:5004` and call `POST /api/shipments/simulate-failure`:

```json
{
  "shouldFail": true
}
```

Place another order from Order Service. Then verify:

- order ends in `Cancelled`
- payment is first processed, then refunded
- inventory is released afterward
- logs show the compensation chain in reverse order

Disable the toggle afterward:

```json
{
  "shouldFail": false
}
```

## Health Endpoints

- `http://localhost:5001/health`
- `http://localhost:5002/health`
- `http://localhost:5003/health`
- `http://localhost:5004/health`

Each endpoint reports:

- database connectivity
- RabbitMQ connectivity

## Project Structure

```text
src/
  Services/
    OrderService/
    InventoryService/
    PaymentService/
    ShippingService/
  Shared/
    SagaFlow.Contracts/
specs/
docker-compose.yml
docker-compose.override.yml
SagaFlow.slnx
README.md
```

## Why Orchestration?

This project uses orchestration because it keeps the business workflow explicit in one place:

- the current saga state is visible
- compensation order is deterministic
- failure handling is easier to reason about
- the demo is easier to explain in interviews and portfolio walkthroughs

For this use case, orchestration is a better fit than choreography because the order lifecycle has a clear central coordinator.

## Deployment Status

The local containerized stack is documented and verified in this repository. A live Railway/Render deployment URL is not included in this workspace yet, so deployment remains a follow-up step outside the local repo changes.

```

## F:\Sagaflow\.dockerignore
```text
.git
.vs
**/bin/
**/obj/
build-diagnostic.txt
order-api-build-diag.txt
shipping-api-build-diag.txt
orderservice-build.log
tmp_update_mt.py

```

## F:\Sagaflow\docker-compose.yml
```text
services:

  # ── Infrastructure ─────────────────────────────────────────────────────────

  rabbitmq:
    image: rabbitmq:management
    container_name: sagaflow-rabbitmq
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    ports:
      - "5672:5672"
      - "15672:15672"
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5
      start_period: 30s
    networks:
      - sagaflow-network

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: sagaflow-sqlserver
    environment:
      SA_PASSWORD: "SagaFlow@123"
      ACCEPT_EULA: "Y"
      MSSQL_PID: "Developer"
    ports:
      - "1433:1433"
    healthcheck:
      test:
        [
          "CMD-SHELL",
          "/opt/mssql-tools18/bin/sqlcmd -S localhost -U SA -P \"$$SA_PASSWORD\" -Q \"SELECT 1\" -C > /dev/null || exit 1"
        ]
      interval: 10s
      timeout: 5s
      retries: 10
      start_period: 30s
    networks:
      - sagaflow-network

  # ── Services ───────────────────────────────────────────────────────────────

  order-service:
    build:
      context: .
      dockerfile: src/Services/OrderService/SagaFlow.OrderService.API/Dockerfile
    container_name: sagaflow-order-service
    ports:
      - "5001:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=SagaFlow.Orders;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True;MultipleActiveResultSets=True"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: guest
      RabbitMQ__Password: guest
    depends_on:
      rabbitmq:
        condition: service_healthy
      sqlserver:
        condition: service_healthy
    networks:
      - sagaflow-network
    restart: on-failure

  inventory-service:
    build:
      context: .
      dockerfile: src/Services/InventoryService/SagaFlow.InventoryService.API/Dockerfile
    container_name: sagaflow-inventory-service
    ports:
      - "5002:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=SagaFlow.Inventory;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True;MultipleActiveResultSets=True"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: guest
      RabbitMQ__Password: guest
    depends_on:
      rabbitmq:
        condition: service_healthy
      sqlserver:
        condition: service_healthy
    networks:
      - sagaflow-network
    restart: on-failure

  payment-service:
    build:
      context: .
      dockerfile: src/Services/PaymentService/SagaFlow.PaymentService.API/Dockerfile
    container_name: sagaflow-payment-service
    ports:
      - "5003:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=SagaFlow.Payments;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True;MultipleActiveResultSets=True"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: guest
      RabbitMQ__Password: guest
    depends_on:
      rabbitmq:
        condition: service_healthy
      sqlserver:
        condition: service_healthy
    networks:
      - sagaflow-network
    restart: on-failure

  shipping-service:
    build:
      context: .
      dockerfile: src/Services/ShippingService/SagaFlow.ShippingService.API/Dockerfile
    container_name: sagaflow-shipping-service
    ports:
      - "5004:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ConnectionStrings__DefaultConnection: "Server=sqlserver;Database=SagaFlow.Shipping;User Id=SA;Password=SagaFlow@123;TrustServerCertificate=True;MultipleActiveResultSets=True"
      RabbitMQ__Host: rabbitmq
      RabbitMQ__Username: guest
      RabbitMQ__Password: guest
    depends_on:
      rabbitmq:
        condition: service_healthy
      sqlserver:
        condition: service_healthy
    networks:
      - sagaflow-network
    restart: on-failure

networks:
  sagaflow-network:
    driver: bridge

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Program.cs
```text
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.OrderService.API.Extensions;
using SagaFlow.OrderService.Application.Sagas;
using SagaFlow.OrderService.Infrastructure;
using SagaFlow.OrderService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddOrderInfrastructure(builder.Configuration);
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<OrderStateMachine>());

builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.ExistingDbContext<OrderDbContext>();
        });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    options.SwaggerDoc("v1", new()
    {
        Title = "SagaFlow — Order Service",
        Version = "v1",
        Description =
            "Saga orchestrator. Manages the full order lifecycle across Inventory, Payment, and Shipping services.\n\n" +
            "Supports full saga history, state filtering, and manual cancellation with compensation."
    });
    options.EnableAnnotations();
    options.DescribeAllParametersInCamelCase();

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddApplicationHealthChecks();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for OrderService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw;
    }
}

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Order Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Program.cs
```text
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.InventoryService.API.Extensions;
using SagaFlow.InventoryService.Application.Consumers;
using SagaFlow.InventoryService.Infrastructure;
using SagaFlow.InventoryService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ───────────────────────────────────────────────────────────────────
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

// ── Infrastructure (EF Core + Repositories) ───────────────────────────────────
builder.Services.AddInventoryInfrastructure(builder.Configuration);

// ── MediatR (CQRS) ────────────────────────────────────────────────────────────
// Scans the Application assembly for all IRequestHandler implementations.
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<ReserveInventoryConsumer>());

// ── MassTransit + RabbitMQ ────────────────────────────────────────────────────
// Registers ReserveInventoryConsumer and ReleaseInventoryConsumer.
// MassTransit auto-creates:
//   - Queue: "reserve-inventory-consumer" → receives ReserveInventoryCommand
//   - Queue: "release-inventory-consumer" → receives ReleaseInventoryCommand
//   - Error queues (DLQ): "{queue-name}_error" for messages that exhaust all retries
builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<ReserveInventoryConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();
});

// ── MVC Controllers ───────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    options.SwaggerDoc("v1", new()
    {
        Title = "SagaFlow — Inventory Service",
        Version = "v1",
        Description =
            "Manages product stock levels.\n\n" +
            "**Saga integration:** This service listens for `ReserveInventoryCommand` and `ReleaseInventoryCommand` " +
            "via RabbitMQ and replies with the appropriate events. Stock mutations are idempotent — " +
            "duplicate messages are safely ignored.\n\n" +
            "**Testing tip:** Use `POST /api/products` to create products, then place orders via the Order Service."
    });
    options.EnableAnnotations();
    options.DescribeAllParametersInCamelCase();

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddApplicationHealthChecks();

// ─────────────────────────────────────────────────────────────────────────────

var app = builder.Build();

// ── Auto-migrate database on startup ─────────────────────────────────────────
// Applies all pending EF Core migrations automatically when the container starts.
// This ensures the database schema is always up to date with no manual steps.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for InventoryService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw; // Re-throw in production to prevent a broken service from accepting traffic.
    }
}

// ─────────────────────────────────────────────────────────────────────────────

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Inventory Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Inventory Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Program.cs
```text
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.PaymentService.API.Extensions;
using SagaFlow.PaymentService.Application.Consumers;
using SagaFlow.PaymentService.Infrastructure;
using SagaFlow.PaymentService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

// ── Infrastructure (EF Core + Repositories) ───────────────────────────────────
builder.Services.AddPaymentInfrastructure(builder.Configuration);

// ── MediatR (CQRS) ────────────────────────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<ProcessPaymentConsumer>());

// ── MassTransit + RabbitMQ ───────────────────────────────────────────────────
builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<ProcessPaymentConsumer>();
    x.AddConsumer<RefundPaymentConsumer>();
});

// ── MVC Controllers ───────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    options.SwaggerDoc("v1", new()
    {
        Title = "SagaFlow — Payment Service",
        Version = "v1",
        Description = "Simulates payment processing. Consumes ProcessPayment and RefundPayment commands. Exposes a failure simulation toggle for Saga compensation demos."
    });
    options.EnableAnnotations();
    options.DescribeAllParametersInCamelCase();

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddApplicationHealthChecks();

// ─────────────────────────────────────────────────────────────────────────────

var app = builder.Build();

// ── Auto-migrate database on startup ─────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for PaymentService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw;
    }
}

// ─────────────────────────────────────────────────────────────────────────────

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Payment Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Program.cs
```text
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Serilog;
using SagaFlow.ShippingService.API.Extensions;
using SagaFlow.ShippingService.Application.Consumers;
using SagaFlow.ShippingService.Infrastructure;
using SagaFlow.ShippingService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration));

// ── Infrastructure (EF Core + Repositories) ───────────────────────────────────
builder.Services.AddShippingInfrastructure(builder.Configuration);

// ── MediatR (CQRS) ────────────────────────────────────────────────────────────
// Scans the Application assembly for all IRequestHandler implementations.
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<CreateShipmentConsumer>());

// ── MassTransit + RabbitMQ ───────────────────────────────────────────────────
// MassTransit auto-creates:
//   - Queue: "create-shipment-consumer"  → receives CreateShipmentCommand
//   - Queue: "cancel-shipment-consumer"  → receives CancelShipmentCommand
//   - Error queues (DLQ): "{queue-name}_error" for messages that exhaust all retries
builder.Services.AddMassTransitWithRabbitMq(builder.Configuration, x =>
{
    x.AddConsumer<CreateShipmentConsumer>();
    x.AddConsumer<CancelShipmentConsumer>();
});

// ── MVC Controllers ───────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml");

    options.SwaggerDoc("v1", new()
    {
        Title = "SagaFlow — Shipping Service",
        Version = "v1",
        Description =
            "Manages shipment creation and tracking.\n\n" +
            "**Saga integration:** This service listens for `CreateShipmentCommand` and `CancelShipmentCommand` " +
            "via RabbitMQ. Shipment creation is idempotent — duplicate messages are safely ignored.\n\n" +
            "**Failure simulation:** Use `POST /api/shipments/simulate-failure` to trigger the Saga's " +
            "most complex 2-step compensation chain: RefundPayment → ReleaseInventory → Cancel Order."
    });
    options.EnableAnnotations();
    options.DescribeAllParametersInCamelCase();

    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddApplicationHealthChecks();

// ─────────────────────────────────────────────────────────────────────────────

var app = builder.Build();

// ── Auto-migrate database on startup ─────────────────────────────────────────
// Applies all pending EF Core migrations automatically when the container starts.
// This ensures the database schema is always up to date with no manual steps.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Applying database migrations for ShippingService...");
        await db.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to apply database migrations. The service will continue but may not function correctly.");
        throw;
    }
}

// ─────────────────────────────────────────────────────────────────────────────

app.UseSerilogRequestLogging();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Shipping Service v1");
    options.RoutePrefix = string.Empty;
    options.DocumentTitle = "SagaFlow — Shipping Service";
});

app.MapControllers();
app.MapApplicationHealthChecks();

app.Run();

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Extensions\HealthCheckExtensions.cs
```text
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using SagaFlow.OrderService.Infrastructure.Persistence;

namespace SagaFlow.OrderService.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApplicationHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DbContextHealthCheck<OrderDbContext>>("order-db")
            .AddCheck<RabbitMqHealthCheck>("rabbitmq");

        return services;
    }

    public static IEndpointConventionBuilder MapApplicationHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteResponseAsync
        });
    }

    private static async Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    duration = entry.Value.Duration.ToString()
                }),
            totalDuration = report.TotalDuration.ToString()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

internal sealed class DbContextHealthCheck<TDbContext> : IHealthCheck
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DbContextHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Database connection check failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection check threw an exception.", ex);
        }
    }
}

internal sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
            UserName = _configuration["RabbitMQ:Username"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        try
        {
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ connection is healthy."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ connection check failed.", ex));
        }
    }
}

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Extensions\HealthCheckExtensions.cs
```text
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using SagaFlow.InventoryService.Infrastructure.Persistence;

namespace SagaFlow.InventoryService.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApplicationHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DbContextHealthCheck<InventoryDbContext>>("inventory-db")
            .AddCheck<RabbitMqHealthCheck>("rabbitmq");

        return services;
    }

    public static IEndpointConventionBuilder MapApplicationHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteResponseAsync
        });
    }

    private static async Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    duration = entry.Value.Duration.ToString()
                }),
            totalDuration = report.TotalDuration.ToString()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

internal sealed class DbContextHealthCheck<TDbContext> : IHealthCheck
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DbContextHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Database connection check failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection check threw an exception.", ex);
        }
    }
}

internal sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
            UserName = _configuration["RabbitMQ:Username"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        try
        {
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ connection is healthy."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ connection check failed.", ex));
        }
    }
}

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Extensions\HealthCheckExtensions.cs
```text
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using SagaFlow.PaymentService.Infrastructure.Persistence;

namespace SagaFlow.PaymentService.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApplicationHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DbContextHealthCheck<PaymentDbContext>>("payment-db")
            .AddCheck<RabbitMqHealthCheck>("rabbitmq");

        return services;
    }

    public static IEndpointConventionBuilder MapApplicationHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteResponseAsync
        });
    }

    private static async Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    duration = entry.Value.Duration.ToString()
                }),
            totalDuration = report.TotalDuration.ToString()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

internal sealed class DbContextHealthCheck<TDbContext> : IHealthCheck
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DbContextHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Database connection check failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection check threw an exception.", ex);
        }
    }
}

internal sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
            UserName = _configuration["RabbitMQ:Username"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        try
        {
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ connection is healthy."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ connection check failed.", ex));
        }
    }
}

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Extensions\HealthCheckExtensions.cs
```text
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using SagaFlow.ShippingService.Infrastructure.Persistence;

namespace SagaFlow.ShippingService.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApplicationHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DbContextHealthCheck<ShippingDbContext>>("shipping-db")
            .AddCheck<RabbitMqHealthCheck>("rabbitmq");

        return services;
    }

    public static IEndpointConventionBuilder MapApplicationHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteResponseAsync
        });
    }

    private static async Task WriteResponseAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    description = entry.Value.Description,
                    duration = entry.Value.Duration.ToString()
                }),
            totalDuration = report.TotalDuration.ToString()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

internal sealed class DbContextHealthCheck<TDbContext> : IHealthCheck
    where TDbContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DbContextHealthCheck(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Database connection check failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection check threw an exception.", ex);
        }
    }
}

internal sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
            UserName = _configuration["RabbitMQ:Username"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        try
        {
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();

            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ connection is healthy."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ connection check failed.", ex));
        }
    }
}

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.Application\Sagas\OrderStateMachine.cs
```text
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
        Event(() => OrderCancellationRequested, x =>
        {
            x.CorrelateById(ctx => ctx.Message.OrderId);
            x.SelectId(ctx => ctx.Message.OrderId);
        });
        Event(() => PaymentRefundCompleted, x => x.CorrelateById(ctx => ctx.Message.OrderId));
        Event(() => InventoryReleaseCompleted, x => x.CorrelateById(ctx => ctx.Message.OrderId));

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
                    context.Saga.CreatedAt = DateTime.UtcNow;
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(ReservingInventory)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    "Initial",
                    nameof(ReservingInventory),
                    nameof(OrderPlacedEvent),
                    orderState: OrderState.Pending,
                    failureReason: null,
                    $"Order placed for customer '{context.Message.CustomerId}'. Dispatching ReserveInventoryCommand."))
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
                    context.Saga.FailureReason = "Order was cancelled before inventory reservation started.";
                    context.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(Cancelled)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(Pending),
                    nameof(Cancelled),
                    nameof(OrderCancellationRequested),
                    orderState: OrderState.Cancelled,
                    failureReason: context.Saga.FailureReason,
                    context.Saga.FailureReason)));

        During(ReservingInventory,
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
                    nameof(ReservingInventory),
                    true,
                    "Cancellation requested while waiting for inventory reservation to complete.")),
            When(InventoryReserved)
                .IfElse(context => context.Saga.CancellationRequested,
                    cancelled => cancelled
                        .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                        .TransitionTo(ReleasingInventory)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(ReservingInventory),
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
                        })
                        .Publish(context => new InventoryReleaseCompleted
                        {
                            OrderId = context.Saga.CorrelationId
                        }),
                    proceed => proceed
                        .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                        .TransitionTo(ProcessingPayment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(ReservingInventory),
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
                    nameof(ReservingInventory),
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
                        })
                        .Publish(context => new PaymentRefundCompleted
                        {
                            OrderId = context.Saga.CorrelationId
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
                })
                .Publish(context => new InventoryReleaseCompleted
                {
                    OrderId = context.Saga.CorrelationId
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
                        .TransitionTo(RefundingPayment)
                        .ThenAsync(context => PersistTransitionAsync(
                            context,
                            nameof(CreatingShipment),
                            nameof(RefundingPayment),
                            nameof(ShipmentCreatedEvent),
                            orderState: null,
                            failureReason: null,
                            "Shipment was created after a manual cancellation request; cancelling shipment and refunding payment."))
                        .Publish(context => new CancelShipmentCommand
                        {
                            OrderId = context.Saga.CorrelationId
                        })
                        .Publish(context => new RefundPaymentCommand
                        {
                            OrderId = context.Saga.CorrelationId,
                            Amount = context.Saga.Amount
                        })
                        .Publish(context => new PaymentRefundCompleted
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
                })
                .Publish(context => new PaymentRefundCompleted
                {
                    OrderId = context.Saga.CorrelationId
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
            When(PaymentRefundCompleted)
                .Then(context => context.Saga.UpdatedAt = DateTime.UtcNow)
                .TransitionTo(ReleasingInventory)
                .ThenAsync(context => PersistTransitionAsync(
                    context,
                    nameof(RefundingPayment),
                    nameof(ReleasingInventory),
                    nameof(PaymentRefundCompleted),
                    orderState: null,
                    failureReason: null,
                    "Refund dispatched; releasing reserved inventory next."))
                .Publish(context => new ReleaseInventoryCommand
                {
                    OrderId = context.Saga.CorrelationId,
                    ProductId = context.Saga.ProductId,
                    Quantity = context.Saga.Quantity
                })
                .Publish(context => new InventoryReleaseCompleted
                {
                    OrderId = context.Saga.CorrelationId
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
            When(InventoryReleaseCompleted)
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
                    nameof(InventoryReleaseCompleted),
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
            Ignore(OrderCancellationRequested),
            Ignore(PaymentRefundCompleted),
            Ignore(InventoryReleaseCompleted));

        During(Cancelled,
            Ignore(OrderPlaced),
            Ignore(InventoryReserved),
            Ignore(InventoryReservationFailed),
            Ignore(PaymentProcessed),
            Ignore(PaymentFailed),
            Ignore(ShipmentCreated),
            Ignore(ShipmentFailed),
            Ignore(OrderCancellationRequested),
            Ignore(PaymentRefundCompleted),
            Ignore(InventoryReleaseCompleted));
    }

    public State Pending { get; private set; } = null!;
    public State ReservingInventory { get; private set; } = null!;
    public State ProcessingPayment { get; private set; } = null!;
    public State CreatingShipment { get; private set; } = null!;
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
    public Event<OrderCancellationRequested> OrderCancellationRequested { get; private set; } = null!;
    public Event<PaymentRefundCompleted> PaymentRefundCompleted { get; private set; } = null!;
    public Event<InventoryReleaseCompleted> InventoryReleaseCompleted { get; private set; } = null!;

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

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.Infrastructure\DependencyInjection.cs
```text
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaFlow.OrderService.Application.Abstractions;
using SagaFlow.OrderService.Domain.Repositories;
using SagaFlow.OrderService.Infrastructure.Persistence;
using SagaFlow.OrderService.Infrastructure.Persistence.Repositories;

namespace SagaFlow.OrderService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Ensure it is set via appsettings.json or environment variable " +
                "'ConnectionStrings__DefaultConnection'.");

        services.AddDbContext<OrderDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            })
            .ConfigureWarnings(warnings =>
                warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderSagaPersistence, OrderSagaPersistence>();

        return services;
    }
}

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.Application\Consumers\ReserveInventoryConsumer.cs
```text
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.InventoryService.Application.Commands.ReserveStock;
using SagaFlow.InventoryService.Application.Common.Interfaces;
using SagaFlow.InventoryService.Domain.Exceptions;

namespace SagaFlow.InventoryService.Application.Consumers;

/// <summary>
/// Handles <see cref="ReserveInventoryCommand"/> sent by the OrderStateMachine.
/// Implements idempotency: duplicate messages re-publish the success event without re-deducting stock.
/// Publishes <see cref="InventoryReservedEvent"/> on success.
/// Publishes <see cref="InventoryReservationFailedEvent"/> when stock is insufficient.
/// </summary>
public sealed class ReserveInventoryConsumer : IConsumer<ReserveInventoryCommand>
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<ReserveInventoryConsumer> _logger;

    public ReserveInventoryConsumer(
        IMediator mediator,
        IIdempotencyRepository idempotency,
        ILogger<ReserveInventoryConsumer> logger)
    {
        _mediator = mediator;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReserveInventoryCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ReserveInventory";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing ReserveInventory for Order {OrderId}, Product {ProductId}, Quantity {Quantity}",
            msg.OrderId, msg.ProductId, msg.Quantity);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate ReserveInventory message for Order {OrderId} (key: {Key}). Re-publishing success event.",
                msg.OrderId, key);

            await context.Publish(new InventoryReservedEvent
            {
                OrderId = msg.OrderId,
                ProductId = msg.ProductId,
                Quantity = msg.Quantity
            });
            return;
        }

        // ── 2. Business logic via MediatR ─────────────────────────────────────
        try
        {
            await _mediator.Send(new ReserveStockCommand(
                msg.OrderId,
                msg.ProductId,
                msg.Quantity,
                key), context.CancellationToken);

            // ── 3. Publish success event ──────────────────────────────────────
            await context.Publish(new InventoryReservedEvent
            {
                OrderId = msg.OrderId,
                ProductId = msg.ProductId,
                Quantity = msg.Quantity
            });

            _logger.LogInformation(
                "Inventory reserved for Order {OrderId}. Product {ProductId}, Quantity {Quantity}.",
                msg.OrderId, msg.ProductId, msg.Quantity);
        }
        catch (InsufficientStockException ex)
        {
            // Intentionally not saving idempotency record here — a genuine failure is not
            // "already processed". Retries should be able to attempt again (e.g., if stock is restocked).
            _logger.LogWarning(
                "Insufficient stock for Order {OrderId}: {Reason}",
                msg.OrderId, ex.Message);

            await context.Publish(new InventoryReservationFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "InsufficientStock"
            });
        }
    }
}

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.Application\Consumers\ReleaseInventoryConsumer.cs
```text
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.InventoryService.Application.Commands.ReleaseStock;
using SagaFlow.InventoryService.Application.Common.Interfaces;

namespace SagaFlow.InventoryService.Application.Consumers;

/// <summary>
/// Handles <see cref="ReleaseInventoryCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs when payment or shipping fails — it restores previously reserved stock.
/// Implements idempotency: duplicate compensation messages do not double-restore stock.
/// </summary>
public sealed class ReleaseInventoryConsumer : IConsumer<ReleaseInventoryCommand>
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<ReleaseInventoryConsumer> _logger;

    public ReleaseInventoryConsumer(
        IMediator mediator,
        IIdempotencyRepository idempotency,
        ILogger<ReleaseInventoryConsumer> logger)
    {
        _mediator = mediator;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ReleaseInventoryCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ReleaseInventory";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing ReleaseInventory for Order {OrderId}, Product {ProductId}, Quantity {Quantity}",
            msg.OrderId, msg.ProductId, msg.Quantity);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "[COMPENSATION] Duplicate ReleaseInventory message for Order {OrderId} (key: {Key}). Skipping.",
                msg.OrderId, key);
            return;
        }

        // ── 2. Business logic via MediatR ─────────────────────────────────────
        await _mediator.Send(new ReleaseStockCommand(
            msg.OrderId,
            msg.ProductId,
            msg.Quantity,
            key), context.CancellationToken);

        // ── 3. Log compensation completion ────────────────────────────────────
        // ReleaseInventory is a Saga compensation step — log it prominently so the audit trail
        // in logs clearly shows that a rollback occurred for this order.
        _logger.LogInformation(
            "[COMPENSATION] Inventory released for Order {OrderId}. " +
            "Product {ProductId}, Quantity {Quantity} restored. " +
            "This is a compensating transaction triggered by a downstream failure.",
            msg.OrderId, msg.ProductId, msg.Quantity);

        // Note: ReleaseInventory does NOT publish a reply event here.
        // The OrderStateMachine moves to Cancelled state via the InventoryReserved event
        // when it processes this message in the ReleasingInventory state.
        // Publishing InventoryReservedEvent from here would be ambiguous, so the Saga
        // handles the state transition through its own event correlation.
    }
}

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.Application\Consumers\ProcessPaymentConsumer.cs
```text
using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Domain.Entities;
using SagaFlow.PaymentService.Domain.Repositories;

namespace SagaFlow.PaymentService.Application.Consumers;

/// <summary>
/// Handles <see cref="ProcessPaymentCommand"/> sent by the OrderStateMachine.
///
/// Behavior:
///   - Always performs an idempotency check first. Duplicate messages re-publish the
///     original outcome event without mutating state again.
///   - If <see cref="IFailureSimulationService.ShouldFail"/> is true, publishes
///     <see cref="PaymentFailedEvent"/> (triggers Saga compensation: release inventory → cancel order).
///   - Otherwise, creates a Payment entity with a generated TransactionId and publishes
///     <see cref="PaymentProcessedEvent"/> (triggers Saga to proceed to CreateShipment).
/// </summary>
public sealed class ProcessPaymentConsumer : IConsumer<ProcessPaymentCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<ProcessPaymentConsumer> _logger;

    public ProcessPaymentConsumer(
        IPaymentRepository payments,
        IIdempotencyRepository idempotency,
        IFailureSimulationService failureSimulation,
        ILogger<ProcessPaymentConsumer> logger)
    {
        _payments = payments;
        _idempotency = idempotency;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProcessPaymentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:ProcessPayment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing payment for Order {OrderId}, Customer {CustomerId}, Amount {Amount:C}",
            msg.OrderId, msg.CustomerId, msg.Amount);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate ProcessPayment message for Order {OrderId} (key: {Key}). Re-publishing original outcome.",
                msg.OrderId, key);

            // Re-publish the correct outcome event. We determine which one by looking
            // at the persisted payment record.
            await RepublishOutcomeAsync(context, msg.OrderId);
            return;
        }

        // ── 2. Check failure simulation flag ──────────────────────────────────
        if (_failureSimulation.ShouldFail)
        {
            _logger.LogWarning(
                "Payment failure simulation is ACTIVE for Order {OrderId}. Publishing PaymentFailedEvent.",
                msg.OrderId);

            // We do NOT save an idempotency record on a simulated failure so that:
            // a) Retries can attempt again if the flag is toggled off.
            // b) The behavior is intentional — failed payments are retriable.
            // This mirrors the InsufficientStockException pattern in InventoryService.
            var payment = Payment.Create(msg.OrderId, msg.Amount, msg.CustomerId);
            payment.MarkFailed();
            await _payments.AddAsync(payment, context.CancellationToken);
            await _payments.SaveChangesAsync(context.CancellationToken);

            await context.Publish(new PaymentFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "PaymentFailed"
            });
            return;
        }

        // ── 3. Happy path: process the payment ────────────────────────────────
        var transactionId = $"TXN-{Guid.NewGuid():N}".ToUpperInvariant();
        var processedPayment = Payment.Create(msg.OrderId, msg.Amount, msg.CustomerId);
        processedPayment.MarkProcessed(transactionId);

        // Stage idempotency record — committed atomically below with SaveChangesAsync.
        await _idempotency.StageAsync(key, context.CancellationToken);

        await _payments.AddAsync(processedPayment, context.CancellationToken);
        await _payments.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new PaymentProcessedEvent
        {
            OrderId = msg.OrderId,
            TransactionId = transactionId
        });

        _logger.LogInformation(
            "Payment processed for Order {OrderId}. TransactionId: {TransactionId}",
            msg.OrderId, transactionId);
    }

    /// <summary>
    /// Re-publishes the correct outcome event for a duplicate message.
    /// Looks up the persisted payment to determine whether it was processed or failed.
    /// </summary>
    private async Task RepublishOutcomeAsync(ConsumeContext<ProcessPaymentCommand> context, Guid orderId)
    {
        var payment = await _payments.GetByOrderIdAsync(orderId, context.CancellationToken);

        if (payment?.TransactionId is not null)
        {
            await context.Publish(new PaymentProcessedEvent
            {
                OrderId = orderId,
                TransactionId = payment.TransactionId
            });
        }
        else
        {
            // The original attempt failed — re-publish failure so the Saga can retry compensation.
            await context.Publish(new PaymentFailedEvent
            {
                OrderId = orderId,
                Reason = "PaymentFailed"
            });
        }
    }
}

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.Application\Consumers\RefundPaymentConsumer.cs
```text
using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.PaymentService.Application.Common.Interfaces;
using SagaFlow.PaymentService.Domain.Repositories;

namespace SagaFlow.PaymentService.Application.Consumers;

/// <summary>
/// Handles <see cref="RefundPaymentCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs when shipping fails — it marks the payment as Refunded so the
/// order can be cleanly cancelled.
///
/// Idempotency: duplicate refund messages are safely ignored. This is critical because
/// the Saga state machine may retry compensation if it doesn't receive a timely response.
/// </summary>
public sealed class RefundPaymentConsumer : IConsumer<RefundPaymentCommand>
{
    private readonly IPaymentRepository _payments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<RefundPaymentConsumer> _logger;

    public RefundPaymentConsumer(
        IPaymentRepository payments,
        IIdempotencyRepository idempotency,
        ILogger<RefundPaymentConsumer> logger)
    {
        _payments = payments;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<RefundPaymentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:RefundPayment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing RefundPayment for Order {OrderId}, Amount {Amount:C}",
            msg.OrderId, msg.Amount);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "[COMPENSATION] Duplicate RefundPayment message for Order {OrderId} (key: {Key}). Skipping.",
                msg.OrderId, key);
            return;
        }

        // ── 2. Load the payment and transition to Refunded ────────────────────
        var payment = await _payments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

        if (payment is null)
        {
            // This can happen if ProcessPaymentConsumer never persisted a payment
            // (e.g., simulated failure where no record was created). Safe to skip.
            _logger.LogWarning(
                "[COMPENSATION] No payment record found for Order {OrderId}. " +
                "Nothing to refund — may have failed before processing. Skipping.",
                msg.OrderId);
            return;
        }

        // MarkRefunded enforces the domain rule: only Processed payments can be refunded.
        // If the payment is already Refunded (race condition), MarkRefunded will throw —
        // but the idempotency check above prevents this scenario.
        payment.MarkRefunded();

        // Stage the idempotency record alongside the payment mutation — single atomic commit.
        await _idempotency.StageAsync(key, context.CancellationToken);
        await _payments.SaveChangesAsync(context.CancellationToken);

        // ── 3. Log compensation completion ────────────────────────────────────
        _logger.LogInformation(
            "[COMPENSATION] Payment refunded for Order {OrderId}. " +
            "Original TransactionId: {TransactionId}, Amount: {Amount:C}. " +
            "This is a compensating transaction triggered by a downstream shipping failure.",
            msg.OrderId, payment.TransactionId, msg.Amount);

        // Note: RefundPaymentConsumer does NOT publish a reply event.
        // The OrderStateMachine observes the absence of further events in the
        // RefundingPayment state and proceeds to cancel the order after sending
        // ReleaseInventoryCommand. The Saga drives the state machine forward.
    }
}

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.Application\Consumers\CreateShipmentConsumer.cs
```text
using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.Contracts.Events;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Domain.Entities;
using SagaFlow.ShippingService.Domain.Repositories;

namespace SagaFlow.ShippingService.Application.Consumers;

/// <summary>
/// Handles <see cref="CreateShipmentCommand"/> sent by the OrderStateMachine.
///
/// Behavior:
///   - Always performs an idempotency check first. Duplicate messages re-publish the
///     original outcome event without mutating state again.
///   - If <see cref="IFailureSimulationService.ShouldFail"/> is true, publishes
///     <see cref="ShipmentFailedEvent"/> (triggers Saga's most complex compensation:
///     RefundPayment → ReleaseInventory → Cancel).
///   - Otherwise, generates a fake tracking number, persists the shipment, and publishes
///     <see cref="ShipmentCreatedEvent"/> (triggers Saga to transition to Completed).
/// </summary>
public sealed class CreateShipmentConsumer : IConsumer<CreateShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IFailureSimulationService _failureSimulation;
    private readonly ILogger<CreateShipmentConsumer> _logger;

    public CreateShipmentConsumer(
        IShipmentRepository shipments,
        IIdempotencyRepository idempotency,
        IFailureSimulationService failureSimulation,
        ILogger<CreateShipmentConsumer> logger)
    {
        _shipments = shipments;
        _idempotency = idempotency;
        _failureSimulation = failureSimulation;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CreateShipmentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:CreateShipment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "Processing CreateShipment for Order {OrderId}, Customer {CustomerId}, Address: {Address}",
            msg.OrderId, msg.CustomerId, msg.Address);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "Duplicate CreateShipment message for Order {OrderId} (key: {Key}). Re-publishing original outcome.",
                msg.OrderId, key);

            await RepublishOutcomeAsync(context, msg.OrderId);
            return;
        }

        // ── 2. Check failure simulation flag ──────────────────────────────────
        if (_failureSimulation.ShouldFail)
        {
            _logger.LogWarning(
                "Shipment failure simulation is ACTIVE for Order {OrderId}. Publishing ShipmentFailedEvent.",
                msg.OrderId);

            // Persist a Failed record for auditability, but do NOT write an idempotency record.
            // This keeps the failure retriable if the flag is toggled off between attempts.
            var failedShipment = Shipment.Create(msg.OrderId, msg.CustomerId, msg.Address);
            failedShipment.MarkFailed();
            await _shipments.AddAsync(failedShipment, context.CancellationToken);
            await _shipments.SaveChangesAsync(context.CancellationToken);

            await context.Publish(new ShipmentFailedEvent
            {
                OrderId = msg.OrderId,
                Reason = "ShippingFailed"
            });
            return;
        }

        // ── 3. Happy path: create the shipment with a generated tracking number ─
        // Format: SFW-YYYYMMDD-XXXXXXXX (SagaFlow prefix + date + random hex segment)
        var trackingNumber = $"SFW-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var shipment = Shipment.Create(msg.OrderId, msg.CustomerId, msg.Address);
        shipment.MarkCreated(trackingNumber);

        // Stage idempotency record — committed atomically with shipment via SaveChangesAsync.
        await _idempotency.StageAsync(key, context.CancellationToken);

        await _shipments.AddAsync(shipment, context.CancellationToken);
        await _shipments.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new ShipmentCreatedEvent
        {
            OrderId = msg.OrderId,
            TrackingNumber = trackingNumber
        });

        _logger.LogInformation(
            "Shipment created for Order {OrderId}. TrackingNumber: {TrackingNumber}, Address: {Address}",
            msg.OrderId, trackingNumber, msg.Address);
    }

    /// <summary>
    /// Re-publishes the correct outcome event for a duplicate message.
    /// Looks up the persisted shipment to determine whether it was created or failed.
    /// </summary>
    private async Task RepublishOutcomeAsync(ConsumeContext<CreateShipmentCommand> context, Guid orderId)
    {
        var shipment = await _shipments.GetByOrderIdAsync(orderId, context.CancellationToken);

        if (shipment?.TrackingNumber is not null)
        {
            await context.Publish(new ShipmentCreatedEvent
            {
                OrderId = orderId,
                TrackingNumber = shipment.TrackingNumber
            });
        }
        else
        {
            // Original attempt failed — re-publish failure so the Saga can trigger compensation.
            await context.Publish(new ShipmentFailedEvent
            {
                OrderId = orderId,
                Reason = "ShippingFailed"
            });
        }
    }
}

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.Application\Consumers\CancelShipmentConsumer.cs
```text
using MassTransit;
using Microsoft.Extensions.Logging;
using SagaFlow.Contracts.Commands;
using SagaFlow.ShippingService.Application.Common.Interfaces;
using SagaFlow.ShippingService.Domain.Repositories;

namespace SagaFlow.ShippingService.Application.Consumers;

/// <summary>
/// Handles <see cref="CancelShipmentCommand"/> sent by the OrderStateMachine as a compensating action.
/// This consumer runs after a shipment was successfully created but a downstream failure
/// requires the entire saga to be rolled back.
///
/// Idempotency: duplicate cancel messages are safely ignored. Critical because the Saga
/// state machine may retry compensation if it doesn't receive a timely response.
/// </summary>
public sealed class CancelShipmentConsumer : IConsumer<CancelShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IIdempotencyRepository _idempotency;
    private readonly ILogger<CancelShipmentConsumer> _logger;

    public CancelShipmentConsumer(
        IShipmentRepository shipments,
        IIdempotencyRepository idempotency,
        ILogger<CancelShipmentConsumer> logger)
    {
        _shipments = shipments;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CancelShipmentCommand> context)
    {
        var msg = context.Message;
        var key = $"{msg.OrderId}:CancelShipment";
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = msg.OrderId
        });

        _logger.LogInformation(
            "[COMPENSATION] Processing CancelShipment for Order {OrderId}",
            msg.OrderId);

        // ── 1. Idempotency check ──────────────────────────────────────────────
        if (await _idempotency.ExistsAsync(key, context.CancellationToken))
        {
            _logger.LogWarning(
                "[COMPENSATION] Duplicate CancelShipment message for Order {OrderId} (key: {Key}). Skipping.",
                msg.OrderId, key);
            return;
        }

        // ── 2. Load the shipment and transition to Cancelled ──────────────────
        var shipment = await _shipments.GetByOrderIdAsync(msg.OrderId, context.CancellationToken);

        if (shipment is null)
        {
            // This can happen if CreateShipmentConsumer never persisted a shipment.
            // This consumer should not be invoked in that case by the Saga state machine,
            // but we handle it defensively to avoid throwing and hitting the dead-letter queue.
            _logger.LogWarning(
                "[COMPENSATION] No shipment record found for Order {OrderId}. " +
                "Nothing to cancel — may have failed before creation. Skipping.",
                msg.OrderId);
            return;
        }

        // MarkCancelled enforces the domain rule: only Created shipments can be cancelled.
        shipment.MarkCancelled();

        // Stage the idempotency record alongside the shipment mutation — single atomic commit.
        await _idempotency.StageAsync(key, context.CancellationToken);
        await _shipments.SaveChangesAsync(context.CancellationToken);

        // ── 3. Log compensation completion ────────────────────────────────────
        _logger.LogInformation(
            "[COMPENSATION] Shipment cancelled for Order {OrderId}. " +
            "TrackingNumber: {TrackingNumber}. " +
            "This is a compensating transaction — the order saga is being rolled back.",
            msg.OrderId, shipment.TrackingNumber);

        // Note: CancelShipmentConsumer does NOT publish a reply event.
        // CancelShipment is a terminal compensation step — it is triggered only in the
        // Cancelled state of the Saga, so no further Saga state transitions are needed from here.
    }
}

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Dockerfile
```text
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files first for layer-cached restore
COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                           "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Domain/SagaFlow.OrderService.Domain.csproj",         "src/Services/OrderService/SagaFlow.OrderService.Domain/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Application/SagaFlow.OrderService.Application.csproj", "src/Services/OrderService/SagaFlow.OrderService.Application/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Infrastructure/SagaFlow.OrderService.Infrastructure.csproj", "src/Services/OrderService/SagaFlow.OrderService.Infrastructure/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj",               "src/Services/OrderService/SagaFlow.OrderService.API/"]

RUN dotnet restore "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj"

# Copy all source and build
COPY . .
RUN dotnet build "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.OrderService.API.dll"]

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Dockerfile
```text
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                       "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Domain/SagaFlow.InventoryService.Domain.csproj",         "src/Services/InventoryService/SagaFlow.InventoryService.Domain/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Application/SagaFlow.InventoryService.Application.csproj", "src/Services/InventoryService/SagaFlow.InventoryService.Application/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Infrastructure/SagaFlow.InventoryService.Infrastructure.csproj", "src/Services/InventoryService/SagaFlow.InventoryService.Infrastructure/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj",               "src/Services/InventoryService/SagaFlow.InventoryService.API/"]

RUN dotnet restore "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj"

COPY . .
RUN dotnet build "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.InventoryService.API.dll"]

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Dockerfile
```text
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                   "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Domain/SagaFlow.PaymentService.Domain.csproj",           "src/Services/PaymentService/SagaFlow.PaymentService.Domain/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Application/SagaFlow.PaymentService.Application.csproj", "src/Services/PaymentService/SagaFlow.PaymentService.Application/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Infrastructure/SagaFlow.PaymentService.Infrastructure.csproj", "src/Services/PaymentService/SagaFlow.PaymentService.Infrastructure/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj",                 "src/Services/PaymentService/SagaFlow.PaymentService.API/"]

RUN dotnet restore "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj"

COPY . .
RUN dotnet build "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.PaymentService.API.dll"]

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Dockerfile
```text
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                     "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Domain/SagaFlow.ShippingService.Domain.csproj",           "src/Services/ShippingService/SagaFlow.ShippingService.Domain/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Application/SagaFlow.ShippingService.Application.csproj", "src/Services/ShippingService/SagaFlow.ShippingService.Application/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Infrastructure/SagaFlow.ShippingService.Infrastructure.csproj", "src/Services/ShippingService/SagaFlow.ShippingService.Infrastructure/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj",                 "src/Services/ShippingService/SagaFlow.ShippingService.API/"]

RUN dotnet restore "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj"

COPY . .
RUN dotnet build "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.ShippingService.API.dll"]

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Extensions\MassTransitExtensions.cs
```text
using MassTransit;

namespace SagaFlow.OrderService.API.Extensions;

/// <summary>
/// Encapsulates the base MassTransit + RabbitMQ configuration shared across all services.
/// Each service calls this and optionally registers its own consumers via the delegate.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? registerConsumers = null)
    {
        services.AddMassTransit(x =>
        {
            // Consumers and saga state machines are registered here via the delegate.
            // For Phase 0, this is empty. Each service fills this in as it implements its consumers.
            registerConsumers?.Invoke(x);

            x.UsingRabbitMq((ctx, cfg) =>
            {
                var host = configuration["RabbitMQ:Host"] ?? "localhost";
                var username = configuration["RabbitMQ:Username"] ?? "guest";
                var password = configuration["RabbitMQ:Password"] ?? "guest";

                cfg.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                // Retry policy: 3 attempts with exponential backoff.
                // Messages that exhaust all retries are moved to the service's _error queue
                // (MassTransit's built-in Dead Letter equivalent).
                cfg.UseMessageRetry(r =>
                    r.Intervals(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)));

                cfg.UseInMemoryOutbox(ctx);

                // Auto-configure receive endpoints for all registered consumers and sagas.
                // Each endpoint automatically gets a corresponding _error queue for dead-lettering.
                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Extensions\MassTransitExtensions.cs
```text
using MassTransit;

namespace SagaFlow.InventoryService.API.Extensions;

/// <summary>
/// Encapsulates the base MassTransit + RabbitMQ configuration shared across all services.
/// Each service calls this and optionally registers its own consumers via the delegate.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? registerConsumers = null)
    {
        services.AddMassTransit(x =>
        {
            // Consumers are registered here via the delegate.
            // For Phase 0, this is empty. Filled in during Phase 2 (InventoryService implementation).
            registerConsumers?.Invoke(x);

            x.UsingRabbitMq((ctx, cfg) =>
            {
                var host = configuration["RabbitMQ:Host"] ?? "localhost";
                var username = configuration["RabbitMQ:Username"] ?? "guest";
                var password = configuration["RabbitMQ:Password"] ?? "guest";

                cfg.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.UseMessageRetry(r =>
                    r.Intervals(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)));

                cfg.UseInMemoryOutbox(ctx);

                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Extensions\MassTransitExtensions.cs
```text
using MassTransit;

namespace SagaFlow.PaymentService.API.Extensions;

/// <summary>
/// Encapsulates the base MassTransit + RabbitMQ configuration shared across all services.
/// Each service calls this and optionally registers its own consumers via the delegate.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? registerConsumers = null)
    {
        services.AddMassTransit(x =>
        {
            // Consumers are registered here via the delegate.
            // For Phase 0, this is empty. Filled in during Phase 3 (PaymentService implementation).
            registerConsumers?.Invoke(x);

            x.UsingRabbitMq((ctx, cfg) =>
            {
                var host = configuration["RabbitMQ:Host"] ?? "localhost";
                var username = configuration["RabbitMQ:Username"] ?? "guest";
                var password = configuration["RabbitMQ:Password"] ?? "guest";

                cfg.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.UseMessageRetry(r =>
                    r.Intervals(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)));

                cfg.UseInMemoryOutbox(ctx);

                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Extensions\MassTransitExtensions.cs
```text
using MassTransit;

namespace SagaFlow.ShippingService.API.Extensions;

/// <summary>
/// Encapsulates the base MassTransit + RabbitMQ configuration shared across all services.
/// Each service calls this and optionally registers its own consumers via the delegate.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? registerConsumers = null)
    {
        services.AddMassTransit(x =>
        {
            // Consumers are registered here via the delegate.
            // For Phase 0, this is empty. Filled in during Phase 4 (ShippingService implementation).
            registerConsumers?.Invoke(x);

            x.UsingRabbitMq((ctx, cfg) =>
            {
                var host = configuration["RabbitMQ:Host"] ?? "localhost";
                var username = configuration["RabbitMQ:Username"] ?? "guest";
                var password = configuration["RabbitMQ:Password"] ?? "guest";

                cfg.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.UseMessageRetry(r =>
                    r.Intervals(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)));

                cfg.UseInMemoryOutbox(ctx);

                cfg.ConfigureEndpoints(ctx);
            });
        });

        return services;
    }
}

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Controllers\OrdersController.cs
```text
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.OrderService.API.Models.Requests;
using SagaFlow.OrderService.Application.Commands.CancelOrder;
using SagaFlow.OrderService.Application.Commands.PlaceOrder;
using SagaFlow.OrderService.Application.DTOs;
using SagaFlow.OrderService.Application.Queries.GetAllOrders;
using SagaFlow.OrderService.Application.Queries.GetOrderById;
using SagaFlow.OrderService.Application.Queries.GetOrderHistory;
using SagaFlow.OrderService.Domain.Enums;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.OrderService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Create a new order and start the saga.</summary>
    /// <remarks>
    /// This endpoint persists the order in `Pending` state and publishes `OrderPlacedEvent`,
    /// which starts the `OrderStateMachine`.
    /// </remarks>
    [HttpPost]
    [SwaggerOperation(Summary = "Place an order", OperationId = "PlaceOrder", Tags = ["Orders"])]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        var orderId = await _mediator.Send(new PlaceOrderCommand(
            request.CustomerId,
            request.ProductId,
            request.Quantity,
            request.Amount,
            request.ShippingAddress), cancellationToken);

        return CreatedAtAction(nameof(GetOrderById), new { id = orderId }, new
        {
            orderId,
            state = OrderState.Pending.ToString(),
            currentSagaState = "Pending"
        });
    }

    /// <summary>List orders with an optional business-state filter.</summary>
    /// <remarks>
    /// Returns order read models sorted by newest first.
    /// Use the optional `state` query parameter to focus on `Pending`, `Completed`, or `Cancelled` orders.
    /// </remarks>
    [HttpGet]
    [SwaggerOperation(Summary = "List orders", OperationId = "GetAllOrders", Tags = ["Orders"])]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] string? state,
        CancellationToken cancellationToken)
    {
        OrderState? stateFilter = null;

        if (!string.IsNullOrWhiteSpace(state))
        {
            if (!Enum.TryParse<OrderState>(state, ignoreCase: true, out var parsedState))
            {
                ModelState.AddModelError(nameof(state), $"'{state}' is not a valid order state.");
                return ValidationProblem(ModelState);
            }

            stateFilter = parsedState;
        }

        var orders = await _mediator.Send(new GetAllOrdersQuery(stateFilter), cancellationToken);
        return Ok(orders);
    }

    /// <summary>Get a single order snapshot, including the current saga state.</summary>
    /// <remarks>
    /// Returns the customer-visible business state, the internal saga state, and any failure reason
    /// captured during compensation or validation failure.
    /// </remarks>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Get order by ID", OperationId = "GetOrderById", Tags = ["Orders"])]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        return order is null
            ? NotFound(new { message = $"Order '{id}' not found." })
            : Ok(order);
    }

    /// <summary>Request cancellation for an active order.</summary>
    /// <remarks>
    /// Completed orders cannot be cancelled. Active orders are cancelled by the saga using
    /// wait-and-compensate semantics based on the current step.
    /// </remarks>
    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Cancel an order", OperationId = "CancelOrder", Tags = ["Orders"])]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        if (order is null)
            return NotFound(new { message = $"Order '{id}' not found." });

        if (order.State == OrderState.Completed)
        {
            ModelState.AddModelError(nameof(id), "Completed orders cannot be cancelled.");
            return ValidationProblem(ModelState);
        }

        if (order.State == OrderState.Cancelled)
        {
            ModelState.AddModelError(nameof(id), "Order is already cancelled.");
            return ValidationProblem(ModelState);
        }

        await _mediator.Send(new CancelOrderCommand(id), cancellationToken);

        return Accepted(new
        {
            orderId = id,
            message = "Cancellation request accepted."
        });
    }

    /// <summary>Get the ordered saga history for an order.</summary>
    /// <remarks>
    /// Returns the ordered transition/event audit trail for the saga, including compensation steps.
    /// This is the main endpoint for inspecting how an order moved through the orchestrated workflow.
    /// </remarks>
    [HttpGet("{id:guid}/history")]
    [SwaggerOperation(Summary = "Get order history", OperationId = "GetOrderHistory", Tags = ["Orders"])]
    [ProducesResponseType(typeof(IReadOnlyList<OrderHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderHistory(Guid id, CancellationToken cancellationToken)
    {
        var order = await _mediator.Send(new GetOrderByIdQuery(id), cancellationToken);

        if (order is null)
            return NotFound(new { message = $"Order '{id}' not found." });

        var history = await _mediator.Send(new GetOrderHistoryQuery(id), cancellationToken);
        return Ok(history);
    }
}

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Controllers\ProductsController.cs
```text
using MediatR;
using Microsoft.AspNetCore.Mvc;
using SagaFlow.InventoryService.API.Models.Requests;
using SagaFlow.InventoryService.Application.Commands.AdjustStock;
using SagaFlow.InventoryService.Application.Commands.CreateProduct;
using SagaFlow.InventoryService.Application.DTOs;
using SagaFlow.InventoryService.Application.Queries.GetAllProducts;
using SagaFlow.InventoryService.Application.Queries.GetProductById;
using SagaFlow.InventoryService.Domain.Exceptions;
using Swashbuckle.AspNetCore.Annotations;

namespace SagaFlow.InventoryService.API.Controllers;

/// <summary>
/// Manages products and their stock levels.
/// Stock reservation and release are performed automatically by the Saga Orchestrator
/// via RabbitMQ — these endpoints are for product management and monitoring only.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IMediator mediator, ILogger<ProductsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>Create a new product with initial stock.</summary>
    /// <remarks>
    /// The product becomes immediately available for Saga-driven order reservations.
    ///
    ///     POST /api/products
    ///     {
    ///         "name": "Wireless Headphones",
    ///         "price": 79.99,
    ///         "initialStock": 250
    ///     }
    /// </remarks>
    [HttpPost]
    [SwaggerOperation(Summary = "Create a product", OperationId = "CreateProduct", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateProduct(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var productId = await _mediator.Send(
            new CreateProductCommand(request.Name, request.Price, request.InitialStock),
            cancellationToken);

        var product = await _mediator.Send(new GetProductByIdQuery(productId), cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { id = productId }, product);
    }

    /// <summary>List all products with their current real-time stock levels.</summary>
    /// <remarks>
    /// Stock levels reflect all reservations made by active Sagas.
    /// A product with StockQuantity = 0 means all stock has been reserved or the product is out of stock.
    /// </remarks>
    [HttpGet]
    [SwaggerOperation(Summary = "List all products", OperationId = "GetAllProducts", Tags = ["Products"])]
    [ProducesResponseType(typeof(IReadOnlyList<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllProducts(CancellationToken cancellationToken)
    {
        var products = await _mediator.Send(new GetAllProductsQuery(), cancellationToken);
        return Ok(products);
    }

    /// <summary>Get a product by ID.</summary>
    /// <remarks>
    /// Returns the latest persisted product snapshot, including the current stock quantity.
    /// Use this after placing orders to verify whether inventory was reserved or released.
    /// </remarks>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Get product by ID", OperationId = "GetProductById", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var product = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);

        return product is null
            ? NotFound(new { message = $"Product '{id}' not found." })
            : Ok(product);
    }

    /// <summary>Manually set the absolute stock quantity for a product.</summary>
    /// <remarks>
    /// This is an admin/testing operation — it bypasses the Saga and directly overrides stock.
    /// Use this to set up initial stock levels or correct stock after a data issue.
    /// It does NOT affect active Saga reservations.
    ///
    ///     PUT /api/products/{id}/stock
    ///     { "newQuantity": 500 }
    /// </remarks>
    [HttpPut("{id:guid}/stock")]
    [SwaggerOperation(Summary = "Adjust stock (admin)", OperationId = "AdjustStock", Tags = ["Products"])]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _mediator.Send(new AdjustStockCommand(id, request.NewQuantity), cancellationToken);
        }
        catch (ProductNotFoundException)
        {
            return NotFound(new { message = $"Product '{id}' not found." });
        }

        var product = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken);
        return Ok(product);
    }
}

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Models\Requests\PlaceOrderRequest.cs
```text
using System.ComponentModel.DataAnnotations;

namespace SagaFlow.OrderService.API.Models.Requests;

public sealed class PlaceOrderRequest
{
    /// <example>customer-42</example>
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string CustomerId { get; set; } = string.Empty;

    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [Required]
    public Guid ProductId { get; set; }

    /// <example>2</example>
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

    /// <example>199.99</example>
    [Required]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    /// <example>123 Main Street, New York, NY 10001</example>
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string ShippingAddress { get; set; } = string.Empty;
}

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Models\Requests\SimulateFailureRequest.cs
```text
using System.ComponentModel.DataAnnotations;

namespace SagaFlow.PaymentService.API.Models.Requests;

/// <summary>
/// Request body for POST /api/payments/simulate-failure.
/// Controls whether the next ProcessPayment command will be deliberately failed.
/// </summary>
public sealed class SimulateFailureRequest
{
    /// <summary>
    /// Set to <c>true</c> to make the next ProcessPaymentConsumer invocation publish
    /// <c>PaymentFailedEvent</c>, triggering the Saga compensation path.
    /// Set to <c>false</c> to restore normal operation.
    /// </summary>
    /// <example>true</example>
    [Required]
    public bool ShouldFail { get; set; }
}

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Models\Requests\SimulateFailureRequest.cs
```text
using System.ComponentModel.DataAnnotations;

namespace SagaFlow.ShippingService.API.Models.Requests;

/// <summary>
/// Request body for POST /api/shipments/simulate-failure.
/// Controls whether the next CreateShipment command will be deliberately failed.
/// </summary>
public sealed class SimulateFailureRequest
{
    /// <summary>
    /// Set to <c>true</c> to make the next CreateShipmentConsumer invocation publish
    /// <c>ShipmentFailedEvent</c>, triggering the Saga's 2-step compensation chain:
    /// RefundPayment → ReleaseInventory → Cancel.
    /// Set to <c>false</c> to restore normal operation.
    /// </summary>
    /// <example>true</example>
    [Required]
    public bool ShouldFail { get; set; }
}

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\Swagger\RequestExampleOperationFilter.cs
```text
namespace SagaFlow.OrderService.API.Swagger;

internal static class RequestExampleOperationFilter;

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\Swagger\RequestExampleOperationFilter.cs
```text
namespace SagaFlow.InventoryService.API.Swagger;

internal static class RequestExampleOperationFilter;

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\Swagger\RequestExampleOperationFilter.cs
```text
namespace SagaFlow.PaymentService.API.Swagger;

internal static class RequestExampleOperationFilter;

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\Swagger\RequestExampleOperationFilter.cs
```text
namespace SagaFlow.ShippingService.API.Swagger;

internal static class RequestExampleOperationFilter;

```

## F:\Sagaflow\src\Services\OrderService\SagaFlow.OrderService.API\SagaFlow.OrderService.API.csproj
```text
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.2.5" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.4" />
    <PackageReference Include="Serilog.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="10.1.7" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\SagaFlow.OrderService.Infrastructure\SagaFlow.OrderService.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\Shared\SagaFlow.Contracts\SagaFlow.Contracts.csproj" />
  </ItemGroup>

</Project>

```

## F:\Sagaflow\src\Services\InventoryService\SagaFlow.InventoryService.API\SagaFlow.InventoryService.API.csproj
```text
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.2.5" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.4" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="*" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="*" />
    <PackageReference Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" Version="*" />
    <PackageReference Include="Serilog.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="*" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\SagaFlow.InventoryService.Infrastructure\SagaFlow.InventoryService.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\Shared\SagaFlow.Contracts\SagaFlow.Contracts.csproj" />
  </ItemGroup>

</Project>

```

## F:\Sagaflow\src\Services\PaymentService\SagaFlow.PaymentService.API\SagaFlow.PaymentService.API.csproj
```text
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.2.5" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" Version="10.0.5" />
    <PackageReference Include="Serilog.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="10.1.7" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\SagaFlow.PaymentService.Infrastructure\SagaFlow.PaymentService.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\Shared\SagaFlow.Contracts\SagaFlow.Contracts.csproj" />
  </ItemGroup>

</Project>

```

## F:\Sagaflow\src\Services\ShippingService\SagaFlow.ShippingService.API\SagaFlow.ShippingService.API.csproj
```text
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="MassTransit.RabbitMQ" Version="8.2.5" />
    <PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="10.0.4" />
    <PackageReference Include="Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore" Version="10.0.5" />
    <PackageReference Include="Serilog.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="*" />
    <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="10.1.7" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\SagaFlow.ShippingService.Infrastructure\SagaFlow.ShippingService.Infrastructure.csproj" />
    <ProjectReference Include="..\..\..\Shared\SagaFlow.Contracts\SagaFlow.Contracts.csproj" />
  </ItemGroup>

</Project>

```

