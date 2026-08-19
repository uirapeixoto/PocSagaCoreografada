# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A POC implementing a **choreographed saga** (no central orchestrator) for an e-commerce order journey — order → payment → stock → shipping — using Kafka and .NET 8. Four autonomous services communicate exclusively through Kafka events; each owns its own Postgres database (Database per Service). A 5th, optional, read-only service (Saga Dashboard) projects saga status for observability.

The full design is documented in `docs/`:
- `docs/poc-saga-coreografada-kafka-dotnet.md` — the original architecture reference: event flow diagrams, the event envelope contract, Kafka topic table, broker/producer/consumer settings, and the reference `docker-compose.yml`. Treat this as the source of truth for those topics.
- `docs/PRD.md` — requirements and acceptance criteria.
- `docs/SDD.md` — technical design: ADRs, per-service domain model, processing pipeline, resilience/observability decisions.
- `docs/API-CONTRACTS.md` — the formal event payloads and REST endpoints (canonical; check here before changing a contract).
- `docs/TASKS.md` — implementation backlog with real status per phase, plus "how to run locally" instructions.

Read the relevant doc before changing cross-service contracts, architecture, or docker-compose — these docs and the code are expected to stay in sync (see the "Nota de design" pattern used in TASKS.md when the two diverged during implementation).

## Commands

Build everything:
```bash
dotnet build PocSagaCoreografada.slnx
```

Run unit tests (no Docker required) — one service at a time, not as a batch, since `dotnet test` with multiple `.csproj` args fails:
```bash
dotnet test tests/Order.UnitTests/Order.UnitTests.csproj
dotnet test tests/Payment.UnitTests/Payment.UnitTests.csproj
dotnet test tests/Stock.UnitTests/Stock.UnitTests.csproj
dotnet test tests/Shipping.UnitTests/Shipping.UnitTests.csproj
```

Run a single test:
```bash
dotnet test tests/Order.UnitTests/Order.UnitTests.csproj --filter "FullyQualifiedName~CreateOrderCommandHandlerTests"
```

Integration tests (`tests/*.IntegrationTests`) spin up real Postgres via Testcontainers and require Docker running:
```bash
dotnet test tests/Order.IntegrationTests/Order.IntegrationTests.csproj
```

Full local environment (Kafka in KRaft mode, Kafka UI, 5 Postgres instances, all 10 service executables):
```bash
docker compose up --build
```
Kafka UI on `:8080`; Order/Payment/Stock/Shipping/SagaDashboard APIs on `:5101`–`:5105`. Each `*.Api` runs `Database.MigrateAsync()` on startup — no manual `dotnet ef database update` needed in the Docker flow.

Add a new EF Core migration for a service (example: Order):
```bash
dotnet ef migrations add <Name> \
  --project src/Order.Service/Order.Infrastructure/Order.Infrastructure.csproj \
  --startup-project src/Order.Service/Order.Api/Order.Api.csproj \
  --context OrderDbContext \
  --output-dir Persistence/Migrations
```
The pattern is identical for Payment/Stock/Shipping/SagaDashboard — swap the service name and `--context` (`PaymentDbContext`, `StockDbContext`, `ShippingDbContext`, `SagaDashboardDbContext`). Note: the `--startup-project` must directly reference `Microsoft.EntityFrameworkCore.Design` (each `*.Api.csproj` already does) — a transitive reference via `Infrastructure` is not enough for the `dotnet ef` CLI to detect it.

## Architecture

### Solution layout

`PocSagaCoreografada.slnx` groups projects into solution folders mirroring the physical `src/<Service>.Service/` and `tests/` layout. Package versions are centrally managed in `Directory.Packages.props` (`ManagePackageVersionsCentrally`) — add new packages there, then reference by name only (no `Version=`) in each `.csproj`. `Directory.Build.props` sets `net8.0`, nullable, implicit usings for every project.

### Per-service Clean Architecture

Each of the 4 business services (`Order`, `Payment`, `Stock`, `Shipping`) follows the identical 4-project shape, plus a `*.Worker`:

- **`*.Domain`** — aggregates as plain classes with private setters and static factory methods (`Order.Create(...)`, `Payment.CreatePending(...)`). No dependencies on other layers.
- **`*.Application`** — MediatR commands/queries + handlers, one folder per use case (e.g. `Commands/ApprovePayment/`). Depends on `Domain` + `Shared.Contracts` + `Shared.Infrastructure`.
- **`*.Infrastructure`** — EF Core `DbContext` (Npgsql), `IEntityTypeConfiguration<T>` per aggregate, repository implementations, and a `DependencyInjection.cs` exposing two extension methods: `Add<Service>Infrastructure` (persistence only, used by both Api and Worker) and `AddOutboxPublisher` (registers the background outbox-draining hosted service — **only called from `*.Worker`**, never from `*.Api`, so exactly one process per service drains the outbox).
- **`*.Api`** — minimal-API REST endpoints (`Endpoints/*.cs`) for queries and, for Order only, the one write endpoint (`POST /orders`) that starts a saga. Runs EF migrations on startup.
- **`*.Worker`** — a `Generic Host` with no HTTP surface. Wires MediatR, `AddSagaKafka(...)` (Kafka consumers, one per subscribed topic), and `AddOutboxPublisher`. This is where all Kafka event consumption and event publishing actually happens — the Api project never touches Kafka directly except through the outbox table.

`SagaDashboard.Service` is simpler: no `Domain`/`Application` layers, just `Infrastructure` (a single projection entity, `SagaStatusProjection`) + `Api` (read endpoints) + `Worker` (one generic consumer subscribed to all 9 event topics via `Topics.AllEventTopics`).

### Cross-cutting: `src/Shared/`

- **`Shared.Contracts`** — `EventEnvelope<TPayload>` + `EventMetadata`, the 9 event payload records (one file per producing service under `Events/`), and `Topics`/`EventTypes`/`ServiceNames` constants. This is the single source of truth for wire contracts — if you change a payload shape here, update `docs/API-CONTRACTS.md` in the same change.
- **`Shared.Infrastructure`** — the two patterns every service relies on:
  - **Outbox**: `IOutboxRepository` + `OutboxMessage` + `OutboxPublisherService` (a `BackgroundService` that polls pending rows and publishes via `IEventPublisher`). `OutboxRepositoryExtensions.Enqueue<T>()` wraps a payload in `EventEnvelope<T>`, serializes it, and calls `Add()` — this is how every command handler emits an outgoing event, always inside the same DB transaction as the business-state change.
  - **Idempotency**: `IProcessedEventsRepository` + `IdempotencyBehavior<TRequest,TResponse>`, a MediatR pipeline behavior that short-circuits if `request.EventId` (from the `IEventCommand` marker interface) was already processed. Registered as `cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>))` alongside `LoggingBehavior<,>` in each `*.Worker`'s `Program.cs` — only commands that implement `IEventCommand` go through the idempotency check (API-originated commands like `CreateOrderCommand` don't).
- **`Shared.Messaging`** — `AddSagaKafka(configuration, IReadOnlyList<KafkaConsumerRegistration>)` is the one entry point every Worker calls: it registers one idempotent Kafka producer (`acks=all`, used only by the outbox publisher) and one consumer per `KafkaConsumerRegistration` (topic + `IMessageHandler<string>` type), each with manual offset commit (`WithManualMessageCompletion`, `EnableAutoCommit = false`). `RawJsonSerializer` is a deliberate pass-through (de)serializer — the outbox already stores a fully-formed JSON envelope string, so this avoids double-encoding. `KafkaBusHostedService` starts/stops the underlying `IKafkaBus`.

### The saga flow (why the consumers look the way they do)

`Order.Worker` consumes `PaymentRefunded`/`ShipmentFailed` → cancels order. `Payment.Worker` consumes `OrderCreated` → approves/rejects payment, and `StockRejected` → refunds (this second subscription is the compensation trigger — no orchestrator decides it, Payment Service just owns that subscription). `Stock.Worker` consumes `PaymentApproved` → reserves stock or rejects. `Shipping.Worker` consumes `StockReserved` → schedules shipment. Every consumer follows the same shape: deserialize `EventEnvelope<TPayload>` with `JsonSerializerDefaults.Web`, send a MediatR command, call `context.ConsumerContext.Complete()` to commit the offset only after the command (and its outbox write) succeeded.

One contract deviation from the original design worth knowing: `PaymentApprovedPayload` carries `Items` (SKU/quantity), which wasn't in the initial architecture doc — Stock Service needs them to know what to reserve, and Payment Service just forwards what it received in `OrderCreated`. See the "Nota de implementação" in `docs/API-CONTRACTS.md §1.3` and `docs/TASKS.md` Fase 2 for the full rationale.

### Partition key

Every producer call uses `orderId` as the Kafka partition key (`outbox.Enqueue(..., partitionKey: order.OrderId.ToString())`) — this is required to keep all events of one saga ordered within a partition, since Kafka only guarantees order per-partition, not per-topic.
