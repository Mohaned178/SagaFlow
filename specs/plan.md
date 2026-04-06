# SagaFlow — Technical Implementation Plan

## Technology Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core (latest) |
| Language | C# (latest) |
| Messaging | MassTransit (latest) + RabbitMQ (latest) |
| ORM | Entity Framework Core (latest) |
| Database | SQL Server (latest) — one per service |
| Containerization | Docker + Docker Compose (latest) |
| API Docs | Swashbuckle / Swagger (latest) |
| Logging | Serilog (latest) |
| Architecture | Clean Architecture + CQRS (MediatR) |

---

## Solution Structure

```
SagaFlow/
├── src/
│   ├── Shared/
│   │   └── SagaFlow.Contracts/          # Shared message contracts (Events/Commands)
│   │
│   ├── Services/
│   │   ├── OrderService/
│   │   │   ├── SagaFlow.OrderService.Domain/
│   │   │   ├── SagaFlow.OrderService.Application/
│   │   │   │   └── Sagas/
│   │   │   │       └── OrderStateMachine.cs   ← Heart of the system
│   │   │   ├── SagaFlow.OrderService.Infrastructure/
│   │   │   └── SagaFlow.OrderService.API/
│   │   │
│   │   ├── InventoryService/
│   │   │   ├── SagaFlow.InventoryService.Domain/
│   │   │   ├── SagaFlow.InventoryService.Application/
│   │   │   ├── SagaFlow.InventoryService.Infrastructure/
│   │   │   └── SagaFlow.InventoryService.API/
│   │   │
│   │   ├── PaymentService/
│   │   │   ├── SagaFlow.PaymentService.Domain/
│   │   │   ├── SagaFlow.PaymentService.Application/
│   │   │   ├── SagaFlow.PaymentService.Infrastructure/
│   │   │   └── SagaFlow.PaymentService.API/
│   │   │
│   │   └── ShippingService/
│   │       ├── SagaFlow.ShippingService.Domain/
│   │       ├── SagaFlow.ShippingService.Application/
│   │       ├── SagaFlow.ShippingService.Infrastructure/
│   │       └── SagaFlow.ShippingService.API/
│
├── docker-compose.yml
├── docker-compose.override.yml
└── README.md
```

---

## Contracts (Shared Messages)

### Commands (Orchestrator → Services)
```csharp
// Inventory
ReserveInventory    { OrderId, ProductId, Quantity }
ReleaseInventory    { OrderId, ProductId, Quantity }   // Compensate

// Payment
ProcessPayment      { OrderId, Amount, CustomerId }
RefundPayment       { OrderId, Amount }                // Compensate

// Shipping
CreateShipment      { OrderId, CustomerId, Address }
CancelShipment      { OrderId }                        // Compensate
```

### Events (Services → Orchestrator)
```csharp
// Inventory
InventoryReserved   { OrderId, ProductId, Quantity }
InventoryReservationFailed { OrderId, Reason }

// Payment
PaymentProcessed    { OrderId, TransactionId }
PaymentFailed       { OrderId, Reason }

// Shipping
ShipmentCreated     { OrderId, TrackingNumber }
ShipmentFailed      { OrderId, Reason }
```

---

## Saga State Machine Design

### States
```
Pending
  → InventoryReserved
    → PaymentProcessed
      → Completed
      ↓ (ShipmentFailed)
    → ReleasingInventory → Cancelled
  ↓ (PaymentFailed)
→ ReleasingInventory → Cancelled
↓ (InventoryReservationFailed)
→ Cancelled
```

### State Persistence
```csharp
// OrderSagaState (saved to DB via EF Core)
public class OrderSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }   // = OrderId
    public string CurrentState { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public string CustomerId { get; set; }
    public string? FailureReason { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

---

## API Endpoints

### Order Service (Port 5001)
```
POST   /api/orders              Create order + start Saga
GET    /api/orders              List all orders (paginated, filterable)
GET    /api/orders/{id}         Get order by ID with current state
DELETE /api/orders/{id}         Cancel order (triggers compensation)
GET    /api/orders/{id}/history Full Saga event history
```

### Inventory Service (Port 5002)
```
POST   /api/products            Create product with stock
GET    /api/products            List all products + stock levels
GET    /api/products/{id}       Get product by ID
PUT    /api/products/{id}/stock Adjust stock manually
```

### Payment Service (Port 5003)
```
GET    /api/payments/{orderId}  Get payment status for order
POST   /api/payments/simulate-failure  Toggle failure mode for testing
```

### Shipping Service (Port 5004)
```
GET    /api/shipments/{orderId} Get shipment status for order
```

---

## Failure Simulation Design

PaymentService and ShippingService expose a toggle endpoint to simulate failures. This is essential for demonstrating Saga compensation in Swagger without needing real failure conditions.

```
POST /api/payments/simulate-failure   { "shouldFail": true }
POST /api/shipments/simulate-failure  { "shouldFail": true }
```

---

## Docker Compose Services

```yaml
services:
  rabbitmq:        # Management UI on :15672
  sqlserver:       # Single SQL Server, multiple databases
  order-service:   # :5001
  inventory-service: # :5002
  payment-service:   # :5003
  shipping-service:  # :5004
```

---

## Idempotency Strategy

Each Consumer checks if the operation was already performed using an `IdempotencyKey` (= OrderId + OperationType). If already processed, it publishes the success event again without re-executing the business logic. This handles RabbitMQ redelivery safely.

---

## Logging Strategy

Using Serilog with structured logging. Every Saga state transition logs:
- CorrelationId (OrderId)
- Previous State → New State
- Trigger Event
- Timestamp

This makes the Saga flow fully traceable in logs.
