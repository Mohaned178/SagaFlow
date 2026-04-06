# SagaFlow — Quality Checklist

## How to Use
Run this checklist before considering any phase complete. A "No" answer means work is not done.

---

## Phase 0: Infrastructure

- [ ] `docker-compose up` starts all 4 services, RabbitMQ, and SQL Server without errors
- [ ] RabbitMQ Management UI is accessible at http://localhost:15672
- [ ] All 4 services return 200 on `/health` endpoint
- [ ] All databases are auto-created on startup
- [ ] All migrations run automatically — no manual steps required
- [ ] All project references are correct (no circular dependencies)
- [ ] `SagaFlow.Contracts` has zero dependencies on other projects

---

## Phase 1: Contracts

- [ ] All 13 contracts are defined (6 Commands + 7 Events)
- [ ] All contracts are simple records with no logic
- [ ] All contracts have `OrderId` as the correlation property
- [ ] No contract references any service-specific type
- [ ] Contract project compiles independently

---

## Phase 2: Consumer Services

### Inventory Service
- [ ] `POST /api/products` creates a product and saves to DB
- [ ] `GET /api/products` returns all products with current stock levels
- [ ] `ReserveInventoryConsumer` deducts stock correctly
- [ ] `ReserveInventoryConsumer` publishes `InventoryReservationFailedEvent` when stock is insufficient
- [ ] `ReleaseInventoryConsumer` restores stock correctly
- [ ] Idempotency: sending `ReserveInventoryCommand` twice does NOT deduct stock twice
- [ ] Idempotency: sending `ReleaseInventoryCommand` twice does NOT add stock twice

### Payment Service
- [ ] `GET /api/payments/{orderId}` returns payment status
- [ ] `POST /api/payments/simulate-failure` toggles failure mode
- [ ] `ProcessPaymentConsumer` publishes `PaymentProcessedEvent` in normal mode
- [ ] `ProcessPaymentConsumer` publishes `PaymentFailedEvent` in failure mode
- [ ] `RefundPaymentConsumer` updates payment status to Refunded
- [ ] Idempotency: duplicate payment message does NOT charge twice

### Shipping Service
- [ ] `GET /api/shipments/{orderId}` returns shipment status
- [ ] `POST /api/shipments/simulate-failure` toggles failure mode
- [ ] `CreateShipmentConsumer` generates a tracking number
- [ ] `CreateShipmentConsumer` publishes `ShipmentCreatedEvent` in normal mode
- [ ] `CreateShipmentConsumer` publishes `ShipmentFailedEvent` in failure mode
- [ ] `CancelShipmentConsumer` updates shipment status to Cancelled
- [ ] Idempotency: duplicate shipment message does NOT create two shipments

---

## Phase 3: Saga State Machine

### Happy Path
- [ ] Place order → Inventory reserved → Payment processed → Shipment created → Order `Completed`
- [ ] `GET /api/orders/{id}` returns state `Completed` after happy path
- [ ] `GET /api/orders/{id}/history` shows all 4 transitions in order
- [ ] Stock level in InventoryService is reduced by order quantity
- [ ] Payment record exists in PaymentService with status `Processed`
- [ ] Shipment record exists in ShippingService with a tracking number

### Payment Failure Path
- [ ] Enable payment failure mode
- [ ] Place order → Inventory reserved → Payment fails → Inventory released → Order `Cancelled`
- [ ] Stock level is RESTORED to pre-order level
- [ ] `GET /api/orders/{id}` returns state `Cancelled` with `failureReason: PaymentFailed`
- [ ] `GET /api/orders/{id}/history` shows the compensation step

### Shipping Failure Path
- [ ] Enable shipping failure mode
- [ ] Place order → Inventory reserved → Payment processed → Shipment fails → Payment refunded → Inventory released → Order `Cancelled`
- [ ] Stock level is RESTORED to pre-order level
- [ ] Payment record status is `Refunded`
- [ ] `GET /api/orders/{id}` returns state `Cancelled` with `failureReason: ShippingFailed`
- [ ] `GET /api/orders/{id}/history` shows BOTH compensation steps in correct order

### Manual Cancellation
- [ ] `DELETE /api/orders/{id}` on a `Pending` order triggers cancellation Saga
- [ ] `DELETE /api/orders/{id}` on a `Completed` order returns 400 Bad Request

### Edge Cases
- [ ] Placing order with quantity exceeding stock returns `Cancelled` with `failureReason: InsufficientStock`
- [ ] Placing two simultaneous orders for same product with total quantity = available stock — one succeeds, one fails
- [ ] `GET /api/orders/{id}` for non-existent order returns 404

---

## Phase 4: Observability

- [ ] All Saga state transitions appear in service logs
- [ ] Logs include CorrelationId (OrderId) for all messages
- [ ] Failed messages appear in RabbitMQ Dead Letter Queue (not silently dropped)
- [ ] Compensation actions are clearly logged as such

---

## Phase 5: API Quality

- [ ] All endpoints have Swagger descriptions
- [ ] All endpoints have example request bodies in Swagger
- [ ] All endpoints have documented response codes (200, 201, 400, 404)
- [ ] Swagger UI loads correctly for all 4 services

---

## Phase 6: Deployment

- [ ] `docker-compose up` works from a clean clone — no extra setup steps
- [ ] README has architecture diagram
- [ ] README has Saga flow diagram showing all paths
- [ ] README has step-by-step demo walkthrough
- [ ] Live deployment is accessible (Railway or Render)
- [ ] GitHub repo is public with meaningful commit history

---

## Final CV Readiness Check

- [ ] Can you explain the Saga pattern and your implementation in a 5-minute interview answer?
- [ ] Can you explain the compensation chain for each failure scenario?
- [ ] Can you explain why you chose Orchestration over Choreography?
- [ ] Can you explain how idempotency is implemented and why it's necessary?
- [ ] Does the README clearly state the problem this project solves?
- [ ] Is the GitHub repo link in your CV pointing to a public, working repo?
