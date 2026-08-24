# TASKS — Backlog de Implementação: POC Saga Coreografada

> Backlog rastreável, quebrado por fase e serviço, derivado do roteiro em [poc-saga-coreografada-kafka-dotnet.md §11](./poc-saga-coreografada-kafka-dotnet.md#11-roteiro-sugerido-para-a-demonstração), dos requisitos em [PRD.md](./PRD.md) e do design em [SDD.md](./SDD.md). Marcar `[x]` conforme progride.

---

## Fase 0 — Infraestrutura base

- [x] Criar solution `.slnx` com estrutura de pastas por serviço em `src/`, conforme [SDD.md §1](./SDD.md#1-visão-geral-do-sistema) e [arquitetura §8](./poc-saga-coreografada-kafka-dotnet.md#8-estrutura-de-pastas-por-serviço).
- [x] Criar `docker-compose.yml` na raiz do repo, estendendo o de [arquitetura §10](./poc-saga-coreografada-kafka-dotnet.md#10-docker-composeyml--ambiente-kafka-para-a-poc) com os 5 serviços aplicativos (Order, Payment, Stock, Shipping, Saga Dashboard).
- [ ] Subir o compose e validar: Kafka saudável, 9 tópicos + 9 DLQs criados, Kafka UI acessível em `localhost:8080`, os 5 Postgres acessíveis nas portas 5433–5437. **Bloqueado**: Docker não disponível no ambiente de desenvolvimento usado para esta implementação — validar manualmente antes da demo.
- [x] Criar projeto compartilhado `Shared.Contracts` com `EventEnvelope<T>`, `EventMetadata` e os payloads de [API-CONTRACTS.md §1](./API-CONTRACTS.md#1-eventos--payloads).
- [x] Criar projeto compartilhado `Shared.Infrastructure` com `IOutboxRepository`/`OutboxPublisherService`, `IProcessedEventsRepository`, `IdempotencyBehavior`, `LoggingBehavior`.
- [x] Criar projeto compartilhado `Shared.Messaging` com `AddSagaKafka` (KafkaFlow 4.2.0: producer idempotente `acks=all`, consumer com commit manual `enable.auto.commit=false`, conforme arquitetura §5) e `KafkaBusHostedService`.
- [x] `Directory.Build.props` + `Directory.Packages.props` para TargetFramework e versionamento central de pacotes NuGet.

## Fase 1 — Order Service

- [x] Estrutura Clean Architecture (`Order.Api`, `Order.Application`, `Order.Domain`, `Order.Infrastructure`, `Order.Worker`) conforme [arquitetura §8](./poc-saga-coreografada-kafka-dotnet.md#8-estrutura-de-pastas-por-serviço).
- [x] Agregado `Order` + `OrderStatus` conforme [SDD.md §3.1](./SDD.md#31-order-service).
- [x] `OrderDbContext` (EF Core / Npgsql) + migration `InitialCreate` + tabelas `processed_events` e `outbox_messages`.
- [x] Endpoint `POST /orders` conforme [API-CONTRACTS.md §3.1](./API-CONTRACTS.md#31-order-service-orderapi) — grava pedido + evento `OrderCreated` na outbox, mesma transação.
- [x] Endpoint `GET /orders/{orderId}` e `GET /orders`.
- [x] `OutboxPublisherService` (`IHostedService`, em `Order.Worker`) publicando no tópico `order.created`.
- [x] Consumer de `PaymentFailed` (tópico `payment.failed`) → `CancelOrderCommand` → `OrderCancelled`.
- [x] Consumer de `PaymentRefunded` (tópico `payment.refunded`) → `CancelOrderCommand` → `OrderCancelled`.
- [x] Consumer de `ShipmentFailed` (tópico `shipment.failed`) → `CancelOrderCommand` → `OrderCancelled`.
- [x] `IdempotencyBehavior` no pipeline MediatR conforme [arquitetura §6](./poc-saga-coreografada-kafka-dotnet.md#6-idempotência--traduzindo-o-padrão-do-artigo-para-net).
- [x] Testes unitários dos handlers (`Order.UnitTests` — 5 testes, agregado + `CreateOrderCommandHandler`).
- [x] Testes de integração com Testcontainers/Postgres (`Order.IntegrationTests` — round-trip do agregado com itens owned).

## Fase 2 — Payment Service

- [x] Estrutura Clean Architecture conforme [arquitetura §8](./poc-saga-coreografada-kafka-dotnet.md#8-estrutura-de-pastas-por-serviço).
- [x] Agregado `Payment` + `PaymentStatus`, índice único em `OrderId`, conforme [SDD.md §3.2](./SDD.md#32-payment-service).
- [x] `PaymentDbContext` + migration `InitialCreate` + `processed_events` + `outbox_messages`.
- [x] Gateway de pagamento simulado (`SimulatedPaymentGatewayClient`, determinístico por valor-limite) + Polly (`ResiliencePipeline`, retry exponencial) para retry.
- [x] Consumer de `OrderCreated` → `ApprovePaymentCommand` → publica `PaymentApproved` (com `Items`, ver nota de design abaixo) ou `PaymentFailed`.
- [x] Consumer de `StockRejected` → `RefundPaymentCommand` → publica `PaymentRefunded`.
- [x] `OutboxPublisherService` publicando em `payment.approved`, `payment.failed`, `payment.refunded`.
- [x] Endpoint `GET /payments/{orderId}` conforme [API-CONTRACTS.md §3.2](./API-CONTRACTS.md#32-payment-service-paymentapi).
- [x] `IdempotencyBehavior` reaproveitado do padrão comum (`Shared.Infrastructure`).
- [x] Testes unitários (`Payment.UnitTests` — 6 testes) + integração (`Payment.IntegrationTests`).

> **Nota de design (durante implementação):** `PaymentApprovedPayload` foi estendido com `Items` (não estava no desenho original de [API-CONTRACTS.md](./API-CONTRACTS.md)) porque o Stock Service, que consome exclusivamente esse evento, precisa saber SKUs/quantidades para reservar. Documentado com a justificativa completa em [API-CONTRACTS.md §1.3](./API-CONTRACTS.md#13-paymentapproved-tópico-paymentapproved).

## Fase 3 — Stock Service

- [x] Estrutura Clean Architecture.
- [x] Agregado `StockReservation` + `StockLevel` (tabela `stock_levels`), conforme [SDD.md §3.3](./SDD.md#33-stock-service).
- [x] Seed de `stock_levels` via `HasData`: `SKU-001` (100), `SKU-002` (50), `SKU-OUT-OF-STOCK` (0) — permite forçar `StockRejected` na Demo 2 sem setup manual.
- [x] `StockDbContext` + migration `InitialCreate` + `processed_events` + `outbox_messages`.
- [x] Consumer de `PaymentApproved` → `ReserveStockCommand` → publica `StockReserved` ou `StockRejected`.
- [x] `OutboxPublisherService` publicando em `stock.reserved`, `stock.rejected`.
- [x] Endpoints `GET /stock/{sku}`, `PUT /stock/{sku}` (uso de demo), `GET /reservations/{orderId}` conforme [API-CONTRACTS.md §3.3](./API-CONTRACTS.md#33-stock-service-stockapi).
- [x] Testes unitários (`Stock.UnitTests` — 4 testes) + integração (`Stock.IntegrationTests`).

## Fase 4 — Shipping Service

- [x] Estrutura Clean Architecture.
- [x] Agregado `Shipment`, conforme [SDD.md §3.4](./SDD.md#34-shipping-service).
- [x] `ShippingDbContext` + migration `InitialCreate` + `processed_events` + `outbox_messages`.
- [x] Consumer de `StockReserved` → `ScheduleShipmentCommand` → publica `ShipmentScheduled` (data estimada de +5 dias; ver [SDD.md §9](./SDD.md#9-extensões-possíveis-fora-do-mvp-não-implementar-sem-novo-prd) para a extensão de `ShipmentFailed` de dois saltos, fora de escopo do MVP).
- [x] `OutboxPublisherService` publicando em `shipment.scheduled`.
- [x] Endpoint `GET /shipments/{orderId}` conforme [API-CONTRACTS.md §3.4](./API-CONTRACTS.md#34-shipping-service-shippingapi).
- [x] Testes unitários (`Shipping.UnitTests` — 3 testes) + integração (`Shipping.IntegrationTests`).

## Fase 5 — Integração ponta a ponta

- [x] Adicionar os 5 serviços (API + Worker) ao `docker-compose.yml`, cada um com Dockerfile multi-stage e seu Postgres correspondente.
- [x] Migrations aplicadas automaticamente no startup de cada `*.Api` via `Database.MigrateAsync()`.
- [ ] **Demo 1 (fluxo feliz)**: criar pedido via `POST /orders` e acompanhar `OrderCreated → PaymentApproved → StockReserved → ShipmentScheduled` no Kafka UI e via `GET /orders/{id}`. **Pendente de execução manual** (requer Docker).
- [ ] **Demo 2 (compensação)**: usar `SKU-OUT-OF-STOCK` (já seedado com quantidade 0) ao criar um pedido, observar `StockRejected → PaymentRefunded → OrderCancelled`. **Pendente de execução manual**.
- [ ] Validar critérios de aceite de [PRD.md §7](./PRD.md#7-critérios-de-aceite-da-poc) — depende das Demos 1 e 2 acima.

## Fase 6 — Resiliência e idempotência (opcional, Demo 3)

- [ ] Implementar cenário de teste manual: derrubar `payment-worker` (`docker compose stop payment-worker`) após consumir `OrderCreated` mas antes de comitar offset, subir de novo e validar que não há dupla cobrança (a tabela `processed_events` já implementa a garantia — falta o teste manual do cenário).
- [ ] Configurar middleware de retry/DLQ automático no KafkaFlow. **Status atual:** DLQs criadas no compose (`kafka-topics-init`), mas sem retry automático nem roteamento de poison message — está documentado como decisão consciente de escopo em [SDD.md ADR-10](./SDD.md#2-decisões-de-arquitetura-adrs-resumidos).
- [ ] Testar cenário de mensagem poison (payload malformado) indo para a DLQ correta.

## Fase 7 — Observabilidade (opcional, Demo 4)

- [ ] Instrumentar OpenTelemetry nos 5 serviços (traces), propagando `traceparent` via header Kafka conforme [SDD.md §7](./SDD.md#7-observabilidade). **Não implementado** — os pacotes OpenTelemetry estão pré-declarados em `Directory.Packages.props` mas nenhum serviço os referencia ainda.
- [ ] (Opcional) Adicionar Jaeger ou Zipkin ao `docker-compose.yml` para visualizar as traces.
- [x] Implementar `Saga Dashboard` (`SagaDashboard.Api` + `SagaDashboard.Worker` consumindo os 9 tópicos via `Topics.AllEventTopics`), conforme [SDD.md §3.5](./SDD.md#35-saga-dashboard-opcional-read-only) e [API-CONTRACTS.md §3.5](./API-CONTRACTS.md#35-saga-dashboard-sagadashboardapi-opcional). Projeção `saga_status` com timeline JSON por `correlationId`.
- [ ] Configurar Serilog com enricher de `CorrelationId` em todos os serviços. **Não implementado** — os serviços usam o logging padrão do `Microsoft.Extensions.Logging` (console); Serilog está declarado em `Directory.Packages.props` mas não referenciado.

## Fase 8 — Documentação e wrap-up

- [x] Atualizar este `TASKS.md` com o status real após a implementação.
- [ ] Gravar/roteirizar a apresentação seguindo [arquitetura §11](./poc-saga-coreografada-kafka-dotnet.md#11-roteiro-sugerido-para-a-demonstração) — depende de rodar as Demos 1–2 com Docker.
- [x] Revisar divergências entre o código implementado e o `SDD.md`/`API-CONTRACTS.md` originais — a única divergência real (payload de `PaymentApproved`) foi documentada em ambos os lugares.

---

## Como rodar localmente

1. `docker compose up --build` na raiz do repo (requer Docker Desktop ou engine equivalente).
2. Aguardar `kafka-topics-init` completar (cria os 9 tópicos + 9 DLQs) e os 5 Postgres ficarem `healthy`.
3. Cada `*-api` aplica sua migration automaticamente no startup — não é necessário rodar `dotnet ef database update` manualmente no fluxo Docker.
4. Portas expostas: Kafka UI `8080`, Order API `5101`, Payment API `5102`, Stock API `5103`, Shipping API `5104`, Saga Dashboard API `5105`.
5. Criar um pedido: `POST http://localhost:5101/orders` com `{ "customerId": "<guid>", "items": [{ "sku": "SKU-001", "quantity": 1, "price": 59.90 }] }`.
6. Para forçar compensação, usar `"sku": "SKU-OUT-OF-STOCK"` no lugar de `SKU-001`.
7. Acompanhar em `http://localhost:8080` (Kafka UI) ou `GET http://localhost:5105/sagas?orderId=<id>` (Saga Dashboard).

## Rodar testes localmente (sem Docker)

```bash
dotnet test tests/Order.UnitTests
dotnet test tests/Payment.UnitTests
dotnet test tests/Stock.UnitTests
dotnet test tests/Shipping.UnitTests
```

Os projetos `*.IntegrationTests` usam Testcontainers e exigem Docker rodando.

---

## Documentos relacionados

- [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) — arquitetura de referência.
- [PRD.md](./PRD.md) — requisitos e critérios de aceite.
- [SDD.md](./SDD.md) — design técnico detalhado.
- [API-CONTRACTS.md](./API-CONTRACTS.md) — contratos de evento e REST.
