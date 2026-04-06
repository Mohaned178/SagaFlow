# SagaFlow — Cross-Artifact Analysis

## Purpose
This document validates consistency between constitution.md, specify.md, plan.md, and tasks.md before implementation begins.

---

## ✅ Coverage Matrix

| User Story | Plan Coverage | Tasks Coverage | Risk |
|---|---|---|---|
| US-001: Place order + full Saga | OrderStateMachine, Contracts | TASK-018, TASK-019, TASK-021 | LOW |
| US-002: Check order status | GET /api/orders/{id} | TASK-021 | LOW |
| US-003: Cancel order | DELETE /api/orders/{id}, compensation chain | TASK-018, TASK-019 | MEDIUM |
| US-004: Saga history | GET /api/orders/{id}/history, OrderHistory entity | TASK-017, TASK-021 | LOW |
| US-005: Create product | POST /api/products | TASK-005, TASK-008 | LOW |
| US-006: View products + stock | GET /api/products | TASK-006, TASK-008 | LOW |
| US-007: Rollback on payment failure | Compensation: ReleaseInventory | TASK-018 | HIGH |
| US-008: Rollback on shipping failure | Compensation: RefundPayment + ReleaseInventory | TASK-018 | HIGH |
| US-009: Idempotency | IdempotencyRecord in each service | TASK-006, TASK-010, TASK-014 | MEDIUM |
| US-010: List all orders | GET /api/orders with filters | TASK-019, TASK-021 | LOW |

---

## ✅ Contracts ↔ Consumers Consistency

| Contract | Producer | Consumer | Verified |
|---|---|---|---|
| `OrderPlacedEvent` | OrderService | OrderStateMachine | ✅ |
| `ReserveInventoryCommand` | OrderStateMachine | InventoryService | ✅ |
| `InventoryReservedEvent` | InventoryService | OrderStateMachine | ✅ |
| `InventoryReservationFailedEvent` | InventoryService | OrderStateMachine | ✅ |
| `ProcessPaymentCommand` | OrderStateMachine | PaymentService | ✅ |
| `PaymentProcessedEvent` | PaymentService | OrderStateMachine | ✅ |
| `PaymentFailedEvent` | PaymentService | OrderStateMachine | ✅ |
| `CreateShipmentCommand` | OrderStateMachine | ShippingService | ✅ |
| `ShipmentCreatedEvent` | ShippingService | OrderStateMachine | ✅ |
| `ShipmentFailedEvent` | ShippingService | OrderStateMachine | ✅ |
| `ReleaseInventoryCommand` | OrderStateMachine | InventoryService | ✅ |
| `RefundPaymentCommand` | OrderStateMachine | PaymentService | ✅ |
| `CancelShipmentCommand` | OrderStateMachine | ShippingService | ✅ |

All 13 contracts have exactly one producer and one consumer. No orphaned contracts.

---

## ✅ Constitution Compliance Check

| Principle | Verified In Plan/Tasks |
|---|---|
| Saga-First: No direct HTTP between services | Plan specifies MassTransit-only communication ✅ |
| Failure Is Expected: Compensating Transactions defined | TASK-018 covers all 3 failure paths ✅ |
| Clean Architecture in all services | All 4 services have Domain/Application/Infrastructure/API ✅ |
| Contracts shared, DB isolated | SagaFlow.Contracts project, separate DB per service ✅ |
| Observable: All transitions logged | TASK-022 Serilog logging ✅ |
| Docker-First | TASK-002 docker-compose setup ✅ |
| Swagger as UI | Every API task includes Swagger documentation ✅ |

---

## ⚠️ Identified Risks

### RISK-001: Saga State Persistence Complexity (HIGH)
**Issue:** MassTransit EF Core Saga persistence requires careful configuration of the `OrderDbContext` and the saga repository. Incorrect setup leads to concurrency issues.

**Mitigation:** Use `EntityFrameworkSagaRepository<OrderSagaState>` from MassTransit directly. Follow official MassTransit EF Core documentation precisely. Test with concurrent requests early.

---

### RISK-002: Service Startup Order (MEDIUM)
**Issue:** Services may start before RabbitMQ or SQL Server are ready in Docker Compose.

**Mitigation:** Add `depends_on` with health checks in `docker-compose.yml`. Add retry policy on MassTransit bus start. Add EF Core migration retry on startup.

---

### RISK-003: Compensation Chain Ordering (HIGH)
**Issue:** Compensation must execute in strict reverse order. A bug in the state machine transitions could trigger compensation out of order (e.g., releasing inventory before refunding payment).

**Mitigation:** Write explicit unit tests for each compensation path using MassTransit's test harness before integration testing.

---

### RISK-004: Idempotency Key Design (MEDIUM)
**Issue:** IdempotencyKey must be unique per (OrderId + OperationType) combination, not just OrderId.

**Mitigation:** Key = `$"{orderId}:{operationType}"`. Store in dedicated `IdempotencyRecords` table per service. Check before processing, insert after processing.

---

## ✅ Implementation Order Recommendation

The correct build order to avoid circular dependency and enable incremental testing:

```
1. SagaFlow.Contracts          ← No dependencies
2. InventoryService             ← Simplest consumer logic
3. PaymentService               ← Simulated logic, easy to test
4. ShippingService              ← Same pattern as Payment
5. OrderService (Saga)          ← Depends on all contracts being stable
6. Docker Compose integration   ← Wire everything together
7. Polish + Deploy              ← README, health checks, deployment
```

This order means you can test each consumer independently before building the Saga, which significantly reduces debugging complexity.

---

## ✅ Final Verdict

All artifacts are consistent. No contradictions found between constitution, specification, plan, and tasks.

**Ready to implement.** Begin with TASK-001.
