# SagaFlow — Project Constitution

## Project Identity

**Name:** SagaFlow
**Tagline:** Reliable order orchestration via distributed Saga patterns
**Type:** Production-grade backend API (CV + potential B2B SaaS)
**Version:** 1.0.0

---

## Mission Statement

SagaFlow solves the core consistency problem in distributed e-commerce systems: ensuring that an order either completes fully across all services (Inventory, Payment, Shipping) or rolls back entirely — with zero manual intervention, zero data corruption, and full observability at every step.

---

## Governing Principles

### 1. Saga-First Thinking
Every cross-service operation must go through the Saga Orchestrator. Direct service-to-service HTTP calls are forbidden. All coordination happens via messages.

### 2. Failure Is Expected
Design every component assuming it will fail. Every Consumer must be idempotent. Every Saga step must have a defined Compensating Transaction. Dead Letter Queues must be configured for all queues.

### 3. Clean Architecture Is Non-Negotiable
Each service follows: `Domain → Application → Infrastructure → API`. No business logic in Controllers. No EF Core in Application layer. No domain logic in Infrastructure.

### 4. Contracts Are Shared, Implementation Is Isolated
All message contracts live in a shared `SagaFlow.Contracts` project. Each service owns its own database. No service reads another service's database directly.

### 5. Observable by Default
Every Saga state transition must be logged. Every failure must be recorded with enough context to debug. The Saga State in the database is the source of truth for order status.

### 6. Docker-First
The entire system must start with a single `docker-compose up`. No manual steps. No "it works on my machine." All connection strings point to Docker service names.

### 7. No Version Lock-In
All dependencies are referenced as `latest` unless a specific version is technically required. Dependencies are periodically reviewed.

### 8. Swagger Is the UI
There is no frontend. Swagger is the primary interface for demonstrating the system. All endpoints must be documented with descriptions, request/response examples, and error codes.

---

## Architecture Decisions

| Decision | Choice | Reason |
|---|---|---|
| Messaging | MassTransit + RabbitMQ | Built-in Saga State Machine support |
| Orchestration Pattern | Orchestration (not Choreography) | Centralized control, easier debugging |
| Database | SQL Server (per service) | Familiar stack, EF Core first-class support |
| Auth | None (v1) | Focus on Saga correctness, not auth plumbing |
| Payment | Simulated | Avoid Stripe complexity, still demonstrates the pattern |
| Services | 4 (Order, Inventory, Payment, Shipping) | Realistic without being over-engineered |

---

## What This Project Is NOT

- Not a full e-commerce platform
- Not a frontend application
- Not a microservices deployment tutorial
- Not a Kubernetes project

It is a precise, surgical demonstration of the Saga pattern done correctly.

---

## Definition of Done

A feature is done when:
1. It compiles and runs inside Docker
2. It is tested via Swagger with happy path + at least one failure scenario
3. The Saga State in the database reflects the correct state
4. Compensating transactions execute correctly on failure
5. It is documented in Swagger and README
