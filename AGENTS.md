# Repository Guidelines

## Project Structure & Module Organization
`src/Services` contains four vertical slices: `OrderService`, `InventoryService`, `PaymentService`, and `ShippingService`. Each service is split into `*.API`, `*.Application`, `*.Domain`, and `*.Infrastructure` projects. Shared contracts for cross-service commands and events live in `src/Shared/SagaFlow.Contracts`. The solution entry point is `SagaFlow.sln`. Process notes and planning docs live in `specs/`.

## Build, Test, and Development Commands
Use the solution file from the repository root.

- `dotnet restore SagaFlow.sln`: restore NuGet packages for all services.
- `dotnet build SagaFlow.sln`: compile the full solution targeting .NET 10.
- `dotnet run --project src/Services/OrderService/SagaFlow.OrderService.API`: run one API locally. Swap the project path for another service as needed.
- `docker compose up --build`: start RabbitMQ, SQL Server, and all four services in containers.
- `docker compose up rabbitmq sqlserver`: run infrastructure only, then start an API with `dotnet run`.

## Coding Style & Naming Conventions
Follow standard C# conventions already used across the repo: 4-space indentation, file-scoped namespaces where applicable, `PascalCase` for types and public members, `camelCase` for locals and parameters, and interface names prefixed with `I` such as `IProductRepository`. Keep feature folders cohesive, for example `Application/Commands/CreateProduct` or `API/Controllers`. Nullable reference types and implicit usings are enabled; do not add code that weakens null-safety.

## Testing Guidelines
There are currently no dedicated test projects under `specs` or `src`. When adding tests, place them in separate `*.Tests` projects beside the service they cover and include them in `SagaFlow.sln`. Prefer xUnit for unit and integration tests, name files after the subject under test (for example `CreateShipmentConsumerTests.cs`), and run them with `dotnet test SagaFlow.sln`.

## Commit & Pull Request Guidelines
This workspace does not include `.git`, so historical commit conventions are not inspectable here. Use short, imperative commit subjects such as `Add shipping failure toggle endpoint`. Keep commits scoped to one service or one cross-cutting change. PRs should include a clear summary, linked issue or task, affected services, configuration or migration notes, and API screenshots or sample requests when controller behavior changes.

## Security & Configuration Tips
Connection strings and RabbitMQ settings are supplied through `appsettings*.json`, environment variables, and Docker Compose. Do not commit secrets beyond the local development defaults already present. Avoid editing generated `bin/` and `obj/` outputs or temporary helper files unless the task explicitly requires cleanup.
