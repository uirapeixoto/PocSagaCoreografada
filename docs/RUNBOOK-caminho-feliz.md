# Runbook — Caminho Feliz e Fluxos de Exceção

> Guia operacional: como rodar a POC ponta a ponta e acompanhar um pedido evoluindo pela saga. Complementa [SDD.md](./SDD.md) (design) e [TASKS.md](./TASKS.md) ("Como rodar localmente" — versão resumida). Este documento existe porque criar um pedido via `POST /orders` **não é suficiente sozinho**: a saga só avança se os processos certos estiverem rodando.

---

## 1. Por que o pedido "para" depois do `POST /orders`

Não existe nenhum endpoint para "avançar" um pedido manualmente — isso é proposital: numa saga coreografada não há orquestrador chamando o próximo passo. O avanço acontece assim:

1. `Order.Api` grava o pedido e enfileira o evento `OrderCreated` na tabela `outbox_messages` do banco `order_db`, na mesma transação (Outbox pattern, ver [SDD.md §5](./SDD.md#5-fluxo-de-processamento-de-um-evento-detalhamento-técnico)).
2. **Só o `Order.Worker`** (processo separado, não a Api) lê essa tabela em background e publica o evento no Kafka.
3. **Só o `Payment.Worker`** está inscrito no tópico `order.created` — ele que reage e continua a cadeia.

Se você só rodou `Order.Api`, o pedido fica com `status: "Created"` para sempre: o evento nunca sai da tabela `outbox_messages` porque nenhum `OutboxPublisherService` está de plantão para publicá-lo, e mesmo que estivesse, não há `Payment.Worker` ouvindo para reagir.

**Resumindo: cada um dos 4 serviços de negócio precisa de 2 processos rodando — a `*.Api` e o `*.Worker`.** A Api sozinha só cria o registro inicial e responde consultas; todo o trabalho de publicar/consumir eventos acontece no Worker.

---

## 2. O que precisa estar de pé

### 2.1 Infraestrutura (Kafka + Postgres)

Mais simples: subir só a infra via compose e rodar o código .NET localmente pela IDE/CLI.

```bash
docker compose up kafka schema-registry kafka-ui kafka-topics-init postgres-order postgres-payment postgres-stock postgres-shipping postgres-saga-dashboard
```

Aguarde `kafka-topics-init` terminar (cria os 9 tópicos + 9 DLQs) antes de subir os serviços .NET.

Alternativa: `docker compose up --build` sobe tudo, infra + os 10 executáveis .NET nos containers. Nesse caso as portas são as do compose (`5101`–`5105`), não as de `launchSettings.json` — não rode os dois ao mesmo tempo.

### 2.2 Os 8 processos .NET (rodando localmente, fora do Docker)

| Serviço | Projeto a rodar | Porta (HTTP, `launchSettings.json`) | Faz o quê |
|---|---|---|---|
| Order | `Order.Api` | `5260` | `POST /orders`, `GET /orders/{id}` |
| Order | `Order.Worker` | — (sem HTTP) | Publica `OrderCreated`; consome `PaymentFailed`/`PaymentRefunded`/`ShipmentFailed` |
| Payment | `Payment.Api` | `5034` | `GET /payments/{orderId}` |
| Payment | `Payment.Worker` | — | Consome `OrderCreated`→ publica `PaymentApproved`/`PaymentFailed`; consome `StockRejected` → publica `PaymentRefunded` |
| Stock | `Stock.Api` | `5134` | `GET /stock/{sku}`, `PUT /stock/{sku}`, `GET /reservations/{orderId}` |
| Stock | `Stock.Worker` | — | Consome `PaymentApproved` → publica `StockReserved`/`StockRejected` |
| Shipping | `Shipping.Api` | `5271` | `GET /shipments/{orderId}` |
| Shipping | `Shipping.Worker` | — | Consome `StockReserved` → publica `ShipmentScheduled` |
| SagaDashboard (opcional) | `SagaDashboard.Api` | `5069` | `GET /sagas/{correlationId}`, `GET /sagas?orderId=` |
| SagaDashboard (opcional) | `SagaDashboard.Worker` | — | Consome todos os 9 tópicos, projeta status agregado |

Cada `*.Worker` é um `BackgroundService`/Generic Host sem porta HTTP — ele aparece rodando no terminal, mas não abre navegador nem Swagger. Isso é esperado.

Via CLI, de raízes de projeto diferentes (ou terminais diferentes):
```bash
dotnet run --project src/Order.Service/Order.Api
dotnet run --project src/Order.Service/Order.Worker
dotnet run --project src/Payment.Service/Payment.Api
dotnet run --project src/Payment.Service/Payment.Worker
dotnet run --project src/Stock.Service/Stock.Api
dotnet run --project src/Stock.Service/Stock.Worker
dotnet run --project src/Shipping.Service/Shipping.Api
dotnet run --project src/Shipping.Service/Shipping.Worker
```
Pela IDE (Visual Studio/Rider): configure **múltiplos projetos de startup** (os 8 acima) para não precisar abrir 8 terminais manualmente.

### 2.3 Checklist antes de criar o pedido

- [ ] `docker compose up` da infra rodando, `kafka-topics-init` já completou (container sai com exit 0)
- [ ] Os 4 `*.Api` rodando (portas 5260/5034/5134/5271)
- [ ] Os 4 `*.Worker` rodando (sem porta, mas sem erro de conexão no log)
- [ ] Nenhum erro de `Connection refused` para Kafka (`localhost:9092`) ou Postgres nos logs dos Workers na inicialização

---

## 2.4 Detalhe que passa despercebido: quem migra o schema

Só as **Apis** rodam `Database.MigrateAsync()` no startup (ver `Program.cs` de cada `*.Api`). Os Workers **não migram** — eles assumem que o schema já existe. Então a ordem de subida importa: suba pelo menos uma vez a Api antes do Worker do mesmo serviço, ou o Worker vai falhar ao tentar gravar em tabelas que ainda não existem (`outbox_messages`, `processed_events`, etc.).

---

## 3. Caminho feliz — passo a passo

```mermaid
sequenceDiagram
    participant Cliente
    participant OrderApi as Order.Api
    participant OrderW as Order.Worker
    participant Kafka
    participant PaymentW as Payment.Worker
    participant StockW as Stock.Worker
    participant ShippingW as Shipping.Worker

    Cliente->>OrderApi: POST /orders
    OrderApi->>OrderApi: grava Order + enfileira OrderCreated (outbox, mesma transação)
    OrderApi-->>Cliente: 201 Created { orderId, status: "Created", correlationId }

    OrderW->>OrderW: OutboxPublisherService lê a outbox (poll a cada 2s)
    OrderW->>Kafka: publica OrderCreated (tópico order.created)

    Kafka->>PaymentW: consome OrderCreated
    PaymentW->>PaymentW: SimulatedPaymentGatewayClient.ChargeAsync(...)
    PaymentW->>Kafka: publica PaymentApproved (tópico payment.approved)

    Kafka->>StockW: consome PaymentApproved
    StockW->>StockW: verifica stock_levels para cada SKU
    StockW->>Kafka: publica StockReserved (tópico stock.reserved)

    Kafka->>ShippingW: consome StockReserved
    ShippingW->>Kafka: publica ShipmentScheduled (tópico shipment.scheduled)
```

### 3.1 Criar o pedido

```http
POST http://localhost:5260/orders
Content-Type: application/json

{
  "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "items": [
    { "sku": "SKU-001", "quantity": 2, "price": 59.90 }
  ]
}
```

Resposta `201`:
```json
{
  "orderId": "b3f1c2e4-9a3d-4e2a-8b41-0f9e2c1a7d55",
  "status": "Created",
  "correlationId": "saga-...-order-b3f1c2e4..."
}
```

Guarde o `orderId` (e o `correlationId`, útil no passo 3.5).

`SKU-001` e `SKU-002` já vêm com estoque disponível (seed em `StockLevelConfiguration.HasData`, ver [TASKS.md Fase 3](./TASKS.md#fase-3--stock-service)) — não precisa fazer nada extra em `Stock.Api` para o caminho feliz.

### 3.2 Acompanhar o pagamento (aprovado automaticamente)

```http
GET http://localhost:5034/payments/{orderId}
```

`SimulatedPaymentGatewayClient` aprova qualquer valor abaixo de `100.000` (ver `Payment.Infrastructure/Gateway/SimulatedPaymentGatewayClient.cs`) — com o payload de exemplo acima (`R$ 119,80`), é sempre aprovado. Se der `404`, o `Payment.Worker` ainda não processou — espere alguns segundos (poll da outbox é a cada 2s em cada etapa) e tente de novo.

### 3.3 Acompanhar a reserva de estoque

```http
GET http://localhost:5134/reservations/{orderId}
```

### 3.4 Acompanhar o envio

```http
GET http://localhost:5271/shipments/{orderId}
```

Resposta esperada com `status: "Scheduled"` e uma `estimatedDeliveryDate` ~5 dias no futuro.

### 3.5 Ver a timeline completa da saga (opcional, mais prático)

Se o Saga Dashboard estiver rodando:
```http
GET http://localhost:5069/sagas?orderId={orderId}
```
Retorna `currentStep`, `status` agregado (`InProgress`/`Completed`/`Compensating`/`Cancelled`) e `eventsTimeline` com todos os eventos já vistos, na ordem — é a forma mais rápida de saber "em que pé está" sem consultar os 4 serviços um por um.

### 3.6 Ver os eventos passando (Kafka UI)

`http://localhost:8080` (se a infra subiu via compose) — navegue pelos tópicos `order.created`, `payment.approved`, `stock.reserved`, `shipment.scheduled` e veja as mensagens chegando conforme cada Worker publica. É o jeito mais direto de confirmar se um Worker está realmente publicando ou se travou em algum ponto.

**Nota**: o `GET /orders/{orderId}` do Order Service **não muda de status automaticamente** para "Completed" no caminho feliz — a arquitetura atual não tem um consumer de `ShipmentScheduled` no Order Service (era opcional, ver [SDD.md §3.1](./SDD.md#31-order-service)). O jeito de confirmar sucesso do caminho feliz hoje é olhar `ShipmentScheduled` (passo 3.4) ou o Saga Dashboard (passo 3.5), não o status do pedido em si.

---

## 4. Fluxos de exceção (compensação)

### 4.1 Estoque insuficiente → estorno automático

```mermaid
sequenceDiagram
    participant OrderApi as Order.Api
    participant PaymentW as Payment.Worker
    participant StockW as Stock.Worker
    participant OrderW as Order.Worker
    participant Kafka

    OrderApi->>Kafka: OrderCreated (com SKU-OUT-OF-STOCK)
    Kafka->>PaymentW: consome OrderCreated
    PaymentW->>Kafka: PaymentApproved
    Kafka->>StockW: consome PaymentApproved
    StockW->>StockW: SKU-OUT-OF-STOCK tem availableQuantity = 0
    StockW->>Kafka: StockRejected

    Kafka->>PaymentW: consome StockRejected
    Note over PaymentW: Payment Service decide sozinho estornar —<br/>nenhum orquestrador manda fazer isso
    PaymentW->>Kafka: PaymentRefunded

    Kafka->>OrderW: consome PaymentRefunded
    OrderW->>OrderW: Order.Cancel()
    OrderW->>Kafka: OrderCancelled
```

**Como forçar esse cenário:** crie um pedido usando o SKU `SKU-OUT-OF-STOCK`, que já vem seedado com `availableQuantity = 0`:

```http
POST http://localhost:5260/orders
Content-Type: application/json

{
  "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "items": [
    { "sku": "SKU-OUT-OF-STOCK", "quantity": 1, "price": 10.00 }
  ]
}
```

Acompanhe:
1. `GET /payments/{orderId}` (porta 5034) — primeiro mostra `Approved`, depois muda para `Refunded`.
2. `GET /reservations/{orderId}` (porta 5134) — mostra `status: "Rejected"`, `rejectionReason: "InsufficientStock"`.
3. `GET /orders/{orderId}` (porta 5260) — eventualmente `status: "Cancelled"`.

Alternativa: zerar o estoque de qualquer outro SKU antes de criar o pedido:
```http
PUT http://localhost:5134/stock/SKU-001
Content-Type: application/json

{ "availableQuantity": 0 }
```

### 4.2 Pagamento recusado pelo gateway (sem chegar a reservar estoque)

Não há necessidade de mexer em estoque: basta um pedido cujo `totalAmount` seja `>= 100.000` (limite fixo no gateway simulado, `Payment.Infrastructure/Gateway/SimulatedPaymentGatewayClient.cs`, constante `RejectionThreshold`).

```http
POST http://localhost:5260/orders
Content-Type: application/json

{
  "customerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "items": [
    { "sku": "SKU-001", "quantity": 1, "price": 150000.00 }
  ]
}
```

Fluxo: `OrderCreated → PaymentFailed → OrderCancelled`. O `Order.Worker` consome `PaymentFailed` via `PaymentFailedConsumer` (mesmo tratamento de `PaymentRefundedConsumer`: cancela o pedido com `Reason: "PaymentFailed"`). Acompanhe com `GET /orders/{orderId}` (porta 5260) até `status: "Cancelled"`.

### 4.3 Idempotência / reentrega (Demo 3, cenário manual)

Para observar a garantia de idempotência descrita em [SDD.md §6](./SDD.md#6-resiliência-e-tratamento-de-erro):
1. Crie um pedido normalmente.
2. Assim que `Payment.Worker` receber `OrderCreated` mas antes de terminar de processar, derrube-o (`Ctrl+C` ou `docker compose stop payment-worker`).
3. Suba de novo. O Kafka reentrega a mensagem (offset não foi commitado); o `IdempotencyBehavior` consulta `processed_events` — se o handler já havia gravado o pagamento antes de cair, o evento é ignorado; se não, processa normalmente. Em nenhum caso duplica a cobrança.

---

## 5. Diagnóstico rápido — "meu pedido não avança"

| Sintoma | Causa provável | Onde olhar |
|---|---|---|
| `GET /orders/{id}` sempre `Created`, nada mais acontece | `Order.Worker` não está rodando (outbox nunca publica) | Logs do `Order.Worker`; tabela `outbox_messages` no `order_db` (`published_at IS NULL` = preso) |
| `OrderCreated` aparece no Kafka UI mas pagamento nunca aparece | `Payment.Worker` não está rodando, ou consumer group travado | Logs do `Payment.Worker`; `GET /payments/{orderId}` retorna 404 |
| Erro de conexão Kafka nos logs do Worker | Infra do compose não subiu, ou Worker aponta para host errado | `appsettings.json` do Worker → `Kafka:BootstrapServers` deve ser `localhost:9092` rodando local, ou `kafka:29092` se o Worker também estiver em container |
| Erro `relation "orders" does not exist` no Worker | Worker subiu antes da Api migrar o schema (ver §2.4) | Rode a `*.Api` correspondente pelo menos uma vez antes do Worker |

---

## Documentos relacionados

- [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) — arquitetura de referência.
- [PRD.md](./PRD.md) — requisitos.
- [SDD.md](./SDD.md) — design técnico detalhado.
- [API-CONTRACTS.md](./API-CONTRACTS.md) — contratos de evento e REST.
- [TASKS.md](./TASKS.md) — backlog e status de implementação.
