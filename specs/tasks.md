# SagaFlow — Implementation Tasks

## Phase 0: Infrastructure Setup

### TASK-001: Create Solution & Projects
- [ ] Create `SagaFlow.sln`
- [ ] Create `SagaFlow.Contracts` class library
- [ ] Create all 4 service project groups (Domain, Application, Infrastructure, API)
- [ ] Add project references (API → Infrastructure → Application → Domain)
- [ ] Add `SagaFlow.Contracts` reference to all Application + API projects

### TASK-002: Docker Compose Setup
- [ ] Create `docker-compose.yml` with: rabbitmq, sqlserver, all 4 services
- [ ] Create `docker-compose.override.yml` for local dev ports
- [ ] Create `Dockerfile` for each service (multi-stage build)
- [ ] Verify `docker-compose up` starts all services successfully
- [ ] Confirm RabbitMQ Management UI accessible at localhost:15672

### TASK-003: MassTransit Base Configuration
- [ ] Install MassTransit + MassTransit.RabbitMQ NuGet in all services
- [ ] Create base `MassTransitExtensions.cs` registration helper
- [ ] Configure RabbitMQ connection with retry policy
- [ ] Configure Dead Letter Queue for all queues

---

## Phase 1: Contracts

### TASK-004: Define All Message Contracts
- [ ] Create `Commands/` folder in Contracts project
  - [ ] `ReserveInventoryCommand.cs`
  - [ ] `ReleaseInventoryCommand.cs`
  - [ ] `ProcessPaymentCommand.cs`
  - [ ] `RefundPaymentCommand.cs`
  - [ ] `CreateShipmentCommand.cs`
  - [ ] `CancelShipmentCommand.cs`
- [ ] Create `Events/` folder in Contracts project
  - [ ] `InventoryReservedEvent.cs`
  - [ ] `InventoryReservationFailedEvent.cs`
  - [ ] `PaymentProcessedEvent.cs`
  - [ ] `PaymentFailedEvent.cs`
  - [ ] `ShipmentCreatedEvent.cs`
  - [ ] `ShipmentFailedEvent.cs`
- [ ] Create `OrderPlacedEvent.cs` (trigger event)

---

## Phase 2: Inventory Service

### TASK-005: Inventory Domain
- [ ] Create `Product.cs` entity (Id, Name, Price, StockQuantity)
- [ ] Create `IProductRepository.cs` interface
- [ ] Create domain method: `ReserveStock(quantity)` with validation
- [ ] Create domain method: `ReleaseStock(quantity)`

### TASK-006: Inventory Application
- [ ] Create CQRS commands/queries via MediatR:
  - [ ] `CreateProductCommand` + Handler
  - [ ] `GetAllProductsQuery` + Handler
  - [ ] `GetProductByIdQuery` + Handler
  - [ ] `AdjustStockCommand` + Handler
- [ ] Create `ReserveInventoryConsumer.cs` (handles `ReserveInventoryCommand`)
  - [ ] Implement idempotency check
  - [ ] Reserve stock or publish `InventoryReservationFailedEvent`
  - [ ] Publish `InventoryReservedEvent` on success
- [ ] Create `ReleaseInventoryConsumer.cs` (handles `ReleaseInventoryCommand`)
  - [ ] Implement idempotency check
  - [ ] Release stock
  - [ ] Log compensation action

### TASK-007: Inventory Infrastructure
- [ ] Create `InventoryDbContext.cs` with EF Core
- [ ] Create `ProductRepository.cs`
- [ ] Create `IdempotencyRecord.cs` entity + table
- [ ] Create EF Core migrations
- [ ] Configure SQL Server connection string

### TASK-008: Inventory API
- [ ] Create `ProductsController.cs`:
  - [ ] `POST /api/products`
  - [ ] `GET /api/products`
  - [ ] `GET /api/products/{id}`
  - [ ] `PUT /api/products/{id}/stock`
- [ ] Add Swagger documentation with examples
- [ ] Register MassTransit Consumers

---

## Phase 3: Payment Service

### TASK-009: Payment Domain
- [ ] Create `Payment.cs` entity (Id, OrderId, Amount, Status, TransactionId)
- [ ] Create `PaymentStatus` enum (Pending, Processed, Refunded, Failed)
- [ ] Create `IPaymentRepository.cs`

### TASK-010: Payment Application
- [ ] Create `ProcessPaymentConsumer.cs`
  - [ ] Implement idempotency check
  - [ ] Simulate success/failure based on toggle flag
  - [ ] Publish `PaymentProcessedEvent` or `PaymentFailedEvent`
- [ ] Create `RefundPaymentConsumer.cs`
  - [ ] Implement idempotency check
  - [ ] Update payment status to Refunded
  - [ ] Log compensation action
- [ ] Create `GetPaymentByOrderIdQuery` + Handler
- [ ] Create `ToggleFailureModeCommand` + Handler

### TASK-011: Payment Infrastructure
- [ ] Create `PaymentDbContext.cs`
- [ ] Create `PaymentRepository.cs`
- [ ] Create EF Core migrations

### TASK-012: Payment API
- [ ] Create `PaymentsController.cs`:
  - [ ] `GET /api/payments/{orderId}`
  - [ ] `POST /api/payments/simulate-failure`
- [ ] Add Swagger documentation

---

## Phase 4: Shipping Service

### TASK-013: Shipping Domain
- [ ] Create `Shipment.cs` entity (Id, OrderId, TrackingNumber, Status, Address)
- [ ] Create `ShipmentStatus` enum (Pending, Created, Cancelled, Failed)
- [ ] Create `IShipmentRepository.cs`

### TASK-014: Shipping Application
- [ ] Create `CreateShipmentConsumer.cs`
  - [ ] Implement idempotency check
  - [ ] Simulate success/failure based on toggle flag
  - [ ] Generate fake tracking number
  - [ ] Publish `ShipmentCreatedEvent` or `ShipmentFailedEvent`
- [ ] Create `CancelShipmentConsumer.cs`
  - [ ] Implement idempotency check
  - [ ] Update shipment status to Cancelled
  - [ ] Log compensation action
- [ ] Create `GetShipmentByOrderIdQuery` + Handler
- [ ] Create `ToggleFailureModeCommand` + Handler

### TASK-015: Shipping Infrastructure
- [ ] Create `ShippingDbContext.cs`
- [ ] Create `ShipmentRepository.cs`
- [ ] Create EF Core migrations

### TASK-016: Shipping API
- [ ] Create `ShipmentsController.cs`:
  - [ ] `GET /api/shipments/{orderId}`
  - [ ] `POST /api/shipments/simulate-failure`
- [ ] Add Swagger documentation

---

## Phase 5: Order Service (Saga Core)

### TASK-017: Order Domain
- [ ] Create `Order.cs` entity (Id, CustomerId, ProductId, Quantity, Amount, State)
- [ ] Create `OrderState` enum (Pending, InventoryReserved, PaymentProcessed, Completed, Cancelled)
- [ ] Create `OrderHistory.cs` entity (OrderId, Event, Timestamp, Details)
- [ ] Create `IOrderRepository.cs`

### TASK-018: Saga State Machine — THE CORE TASK
- [ ] Create `OrderSagaState.cs` implementing `SagaStateMachineInstance`
- [ ] Create `OrderStateMachine.cs` implementing `MassTransitStateMachine<OrderSagaState>`
- [ ] Define all States:
  - [ ] `Pending`
  - [ ] `ReservingInventory`
  - [ ] `ProcessingPayment`
  - [ ] `CreatingShipment`
  - [ ] `ReleasingInventory` (compensation)
  - [ ] `RefundingPayment` (compensation)
  - [ ] `Completed`
  - [ ] `Cancelled`
- [ ] Define all Events (triggers):
  - [ ] `OrderPlaced`
  - [ ] `InventoryReserved` / `InventoryReservationFailed`
  - [ ] `PaymentProcessed` / `PaymentFailed`
  - [ ] `ShipmentCreated` / `ShipmentFailed`
  - [ ] `OrderCancellationRequested`
- [ ] Define all Behaviors (transitions):
  - [ ] Happy Path: Pending → ReservingInventory → ProcessingPayment → CreatingShipment → Completed
  - [ ] Payment Failure: ProcessingPayment → ReleasingInventory → Cancelled
  - [ ] Shipping Failure: CreatingShipment → RefundingPayment → ReleasingInventory → Cancelled
  - [ ] Manual Cancellation: Any active state → appropriate compensation → Cancelled
- [ ] Configure EF Core persistence for `OrderSagaState`

### TASK-019: Order Application
- [ ] Create `PlaceOrderCommand` + Handler (publishes `OrderPlacedEvent`)
- [ ] Create `GetOrderByIdQuery` + Handler
- [ ] Create `GetAllOrdersQuery` + Handler (with filtering)
- [ ] Create `GetOrderHistoryQuery` + Handler
- [ ] Create `CancelOrderCommand` + Handler

### TASK-020: Order Infrastructure
- [ ] Create `OrderDbContext.cs` with `OrderSagaState` + `Order` + `OrderHistory` tables
- [ ] Create `OrderRepository.cs`
- [ ] Create EF Core migrations

### TASK-021: Order API
- [ ] Create `OrdersController.cs`:
  - [ ] `POST /api/orders`
  - [ ] `GET /api/orders`
  - [ ] `GET /api/orders/{id}`
  - [ ] `DELETE /api/orders/{id}`
  - [ ] `GET /api/orders/{id}/history`
- [ ] Add comprehensive Swagger documentation with all examples

---

## Phase 6: Polish & Deploy

### TASK-022: Serilog Structured Logging
- [ ] Add Serilog to all services
- [ ] Configure console sink with structured output
- [ ] Log all Saga state transitions
- [ ] Log all Consumer actions (including compensations)

### TASK-023: Health Checks
- [ ] Add ASP.NET Core Health Checks to all services
- [ ] Check: Database connectivity
- [ ] Check: RabbitMQ connectivity
- [ ] Expose `/health` endpoint

### TASK-024: README
- [ ] Write project overview and problem statement
- [ ] Add ASCII architecture diagram
- [ ] Add Saga flow diagram (happy path + failure paths)
- [ ] Add quickstart: `docker-compose up`
- [ ] Add demo walkthrough with Swagger steps
- [ ] Add tech stack badges

### TASK-025: Deployment
- [ ] Test full `docker-compose up` from clean state
- [ ] Verify all migrations run on startup
- [ ] Verify RabbitMQ queues are auto-created
- [ ] Deploy to Railway
- [ ] Update README with live URL
