# SagaFlow — Specification

## Problem Statement

Small-to-medium e-commerce operators face a critical reliability problem: when an order touches multiple systems (inventory, payment, shipping), partial failures leave data in inconsistent states. A payment succeeds but inventory was never reserved. A shipment starts but the payment failed. These require manual correction, cause customer complaints, and erode trust.

SagaFlow provides a backend API that guarantees **atomicity across distributed services** — an order either completes fully or rolls back completely, automatically.

---

## Actors

| Actor | Description |
|---|---|
| **API Consumer** | Developer or system integrating with SagaFlow |
| **Order Service** | Saga Orchestrator — owns the order lifecycle |
| **Inventory Service** | Manages product stock levels |
| **Payment Service** | Simulates payment processing |
| **Shipping Service** | Manages shipment creation and tracking |

---

## Core User Stories

### Epic 1: Order Lifecycle

**US-001** — As an API Consumer, I want to place an order so that the system reserves inventory, processes payment, and creates a shipment atomically.

**Acceptance Criteria:**
- POST /api/orders creates an order and starts the Saga
- The order starts in `Pending` state
- The Saga proceeds: Reserve Inventory → Process Payment → Create Shipment
- On full success, order reaches `Completed` state
- The response includes the order ID for tracking

---

**US-002** — As an API Consumer, I want to check the status of an order so that I know which Saga step it is currently at.

**Acceptance Criteria:**
- GET /api/orders/{id} returns current order state
- State reflects: Pending, InventoryReserved, PaymentProcessed, Completed, Cancelled
- Response includes timeline of state transitions

---

**US-003** — As an API Consumer, I want to cancel a pending order so that inventory and payment are automatically reversed.

**Acceptance Criteria:**
- DELETE /api/orders/{id} triggers cancellation
- Only cancellable if not yet Completed
- Compensating transactions execute in reverse order
- Order reaches `Cancelled` state

---

**US-004** — As an API Consumer, I want to view the full Saga history of an order so that I can audit every step that occurred.

**Acceptance Criteria:**
- GET /api/orders/{id}/history returns ordered list of Saga events
- Each event includes: step name, timestamp, success/failure, details

---

### Epic 2: Inventory Management

**US-005** — As an API Consumer, I want to add products with stock quantities so that orders can reserve them.

**Acceptance Criteria:**
- POST /api/products creates a product with initial stock
- Product has: id, name, price, stockQuantity

---

**US-006** — As an API Consumer, I want to view all products and their current stock levels.

**Acceptance Criteria:**
- GET /api/products returns all products with real-time stock levels
- Stock reflects reservations made by active Sagas

---

### Epic 3: Failure Scenarios (Core Value)

**US-007** — As an API Consumer, I want the system to automatically rollback when payment fails so that inventory is restored without manual intervention.

**Acceptance Criteria:**
- When PaymentService returns failure, Saga triggers compensation
- InventoryService receives `ReleaseInventory` command
- Stock is restored to pre-order level
- Order reaches `Cancelled` state with reason `PaymentFailed`

---

**US-008** — As an API Consumer, I want the system to automatically rollback when shipping fails so that both payment is refunded and inventory is restored.

**Acceptance Criteria:**
- When ShippingService returns failure, Saga triggers compensation in reverse order
- PaymentService receives `RefundPayment` command first
- InventoryService receives `ReleaseInventory` command second
- Order reaches `Cancelled` state with reason `ShippingFailed`

---

**US-009** — As an API Consumer, I want the system to handle duplicate messages gracefully so that retried messages do not cause double-processing.

**Acceptance Criteria:**
- Each Consumer is idempotent — processing the same message twice produces the same result
- Duplicate reservation does not double-deduct stock
- Duplicate payment does not double-charge

---

### Epic 4: Observability

**US-010** — As an API Consumer, I want to view the current state of all active Sagas so that I can monitor system health.

**Acceptance Criteria:**
- GET /api/orders returns paginated list of orders with their current states
- Filterable by state

---

## Non-Functional Requirements

| Requirement | Target |
|---|---|
| Startup | Full system up via `docker-compose up` in under 2 minutes |
| Idempotency | All Consumers handle duplicate messages safely |
| Observability | All Saga transitions logged with structured logging |
| Documentation | All endpoints documented in Swagger with examples |
| Resilience | Failed messages go to Dead Letter Queue, not lost |

---

## Out of Scope (v1)

- Authentication / Authorization
- Real payment gateway (Stripe, PayPal)
- Frontend / Dashboard UI
- Email / notification system
- Multi-tenancy
- Rate limiting
