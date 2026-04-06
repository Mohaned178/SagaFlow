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
  -> PaymentService publishes PaymentRefundedEvent
  -> OrderStateMachine publishes ReleaseInventoryCommand
  -> InventoryService publishes InventoryReleasedEvent
  -> OrderStateMachine marks order Cancelled
```

### Manual Cancellation

```text
DELETE /api/orders/{id}
  -> OrderStateMachine evaluates current state
  -> if work already progressed, compensation waits for real completion events
  -> reverse order: CancelShipment -> RefundPayment -> ReleaseInventory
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

## Automated Tests

Run the solution tests from the repository root:

```bash
dotnet test SagaFlow.sln
```

Current automated coverage focuses on the highest-risk orchestration behavior in the Order saga:

- order placement enters `Pending` and publishes `ReserveInventoryCommand`
- shipping failure waits for refund and inventory release before reaching `Cancelled`
- manual cancellation after shipment creation compensates in strict reverse order

The test project lives at `src/Services/OrderService/SagaFlow.OrderService.Tests`.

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
SagaFlow.sln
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

The local containerized stack is documented and verified in this repository:

- `docker compose up --build -d` starts all four services plus RabbitMQ and SQL Server
- all four `/health` endpoints return `Healthy`
- `dotnet test SagaFlow.sln` passes

A live Railway/Render deployment URL and public GitHub history are not available from this local workspace, so those two checklist items remain external follow-up work.
