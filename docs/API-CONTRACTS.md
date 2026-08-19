# API Contracts — POC Saga Coreografada

> Contratos formais: payloads de evento Kafka (envelope definido em [poc-saga-coreografada-kafka-dotnet.md §2](./poc-saga-coreografada-kafka-dotnet.md#2-contrato-de-evento)) e endpoints REST de cada serviço. Fonte única para evitar divergência de payload entre serviços durante a implementação. Ver [SDD.md §4](./SDD.md#4-contratos-de-evento--payloads-específicos).

Todo evento usa o envelope genérico:

```csharp
public sealed record EventEnvelope<TPayload>(
    Guid EventId,
    string EventType,
    int Version,
    DateTimeOffset OccurredAt,
    TPayload Payload,
    EventMetadata Metadata);

public sealed record EventMetadata(string CorrelationId, string SourceService);
```

---

## 1. Eventos — payloads

### 1.1 `OrderCreated` (tópico `order.created`)

Publicado por: Order Service. Consumido por: Payment Service, Saga Dashboard.

```csharp
public sealed record OrderCreatedPayload(
    Guid OrderId,
    Guid CustomerId,
    IReadOnlyList<OrderItemPayload> Items,
    decimal TotalAmount);

public sealed record OrderItemPayload(string Sku, int Quantity, decimal Price);
```

### 1.2 `OrderCancelled` (tópico `order.cancelled`)

Publicado por: Order Service. Consumido por: Saga Dashboard (terminal para os demais).

```csharp
public sealed record OrderCancelledPayload(
    Guid OrderId,
    string Reason,        // "PaymentFailed" | "PaymentRefunded" | "ShipmentFailed"
    string CancelledBy);  // sourceService que originou o evento causador (auditoria)
```

### 1.3 `PaymentApproved` (tópico `payment.approved`)

Publicado por: Payment Service. Consumido por: Stock Service, Saga Dashboard.

```csharp
public sealed record PaymentApprovedPayload(
    Guid OrderId,
    Guid PaymentId,
    decimal Amount,
    string GatewayTransactionId,
    IReadOnlyList<OrderItemPayload> Items);
```

> **Nota de implementação:** `Items` foi adicionado ao payload original (que só continha
> `OrderId`/`PaymentId`/`Amount`/`GatewayTransactionId`) porque o Stock Service consome
> exclusivamente este evento e precisa saber quais SKUs/quantidades reservar — sem os itens
> ele não tem o que reservar. O Payment Service repassa adiante os itens que recebeu em
> `OrderCreated`. Alternativa descartada: fazer o Stock Service também consumir `OrderCreated`
> e correlacionar os dois eventos por `OrderId` — rejeitada por adicionar estado de
> correlação e um tópico extra sem necessidade real na POC.

### 1.4 `PaymentFailed` (tópico `payment.failed`)

Publicado por: Payment Service. Consumido por: Order Service, Saga Dashboard.

```csharp
public sealed record PaymentFailedPayload(
    Guid OrderId,
    Guid PaymentId,
    string FailureReason);   // ex: "InsufficientFunds", "GatewayTimeout"
```

### 1.5 `PaymentRefunded` (tópico `payment.refunded`)

Publicado por: Payment Service. Consumido por: Order Service, Saga Dashboard.

```csharp
public sealed record PaymentRefundedPayload(
    Guid OrderId,
    Guid PaymentId,
    decimal RefundedAmount,
    string TriggeredByEvent);  // ex: "StockRejected"
```

### 1.6 `StockReserved` (tópico `stock.reserved`)

Publicado por: Stock Service. Consumido por: Shipping Service, Saga Dashboard.

```csharp
public sealed record StockReservedPayload(
    Guid OrderId,
    Guid ReservationId,
    IReadOnlyList<ReservedItemPayload> Items);

public sealed record ReservedItemPayload(string Sku, int Quantity);
```

### 1.7 `StockRejected` (tópico `stock.rejected`)

Publicado por: Stock Service. Consumido por: Payment Service, Saga Dashboard.

```csharp
public sealed record StockRejectedPayload(
    Guid OrderId,
    string RejectionReason,             // ex: "InsufficientStock"
    IReadOnlyList<string> UnavailableSkus);
```

### 1.8 `ShipmentScheduled` (tópico `shipment.scheduled`)

Publicado por: Shipping Service. Consumido por: Order Service, Saga Dashboard.

```csharp
public sealed record ShipmentScheduledPayload(
    Guid OrderId,
    Guid ShipmentId,
    DateOnly EstimatedDeliveryDate);
```

### 1.9 `ShipmentFailed` (tópico `shipment.failed`)

Publicado por: Shipping Service. Consumido por: Order Service, Saga Dashboard.

```csharp
public sealed record ShipmentFailedPayload(
    Guid OrderId,
    string FailureReason);
```

---

## 2. Regras de versionamento de contrato

- `Version` no envelope começa em `1`. Mudança **breaking** (remoção/renomeação de campo, mudança de tipo) exige incrementar `Version` e o consumer deve suportar ambas as versões durante transição, ou o tópico deve ser tratado como novo contrato.
- Mudança **não breaking** (novo campo opcional) não exige incremento de versão, mas deve ser documentada aqui.
- Nomes de evento sempre no passado (`OrderCreated`, não `CreateOrder`), conforme [arquitetura §2](./poc-saga-coreografada-kafka-dotnet.md#2-contrato-de-evento).

---

## 3. Endpoints REST por serviço

Endpoints mínimos para operar a POC (criar pedido, consultar status, forçar cenário de compensação na demo). Não há autenticação (fora de escopo, ver [PRD.md §3.1](./PRD.md#31-fora-de-escopo)).

### 3.1 Order Service (`Order.Api`)

| Método | Rota | Descrição | Request | Response |
|---|---|---|---|---|
| `POST` | `/orders` | Cria um pedido, publica `OrderCreated` | `{ customerId, items: [{sku, quantity, price}] }` | `201` `{ orderId, status, correlationId }` |
| `GET` | `/orders/{orderId}` | Consulta status atual do pedido | — | `200` `{ orderId, status, totalAmount, createdAt, updatedAt }` ou `404` |
| `GET` | `/orders` | Lista pedidos (paginado, para demo) | query: `?page=&pageSize=` | `200` array de resumo |
| `GET` | `/health` | Health check | — | `200` |

### 3.2 Payment Service (`Payment.Api`)

| Método | Rota | Descrição | Request | Response |
|---|---|---|---|---|
| `GET` | `/payments/{orderId}` | Consulta status do pagamento de um pedido | — | `200` `{ paymentId, orderId, status, amount, gatewayTransactionId }` ou `404` |
| `GET` | `/health` | Health check | — | `200` |

Não expõe endpoint de escrita: pagamento só é criado/alterado reagindo a eventos Kafka, reforçando que não há chamada síncrona no fluxo da saga.

### 3.3 Stock Service (`Stock.Api`)

| Método | Rota | Descrição | Request | Response |
|---|---|---|---|---|
| `GET` | `/stock/{sku}` | Consulta quantidade disponível de um SKU | — | `200` `{ sku, availableQuantity }` |
| `PUT` | `/stock/{sku}` | (uso interno de demo) Ajusta quantidade disponível, para forçar `StockRejected` | `{ availableQuantity }` | `200` |
| `GET` | `/reservations/{orderId}` | Consulta reserva de um pedido | — | `200` ou `404` |
| `GET` | `/health` | Health check | — | `200` |

### 3.4 Shipping Service (`Shipping.Api`)

| Método | Rota | Descrição | Request | Response |
|---|---|---|---|---|
| `GET` | `/shipments/{orderId}` | Consulta status de envio de um pedido | — | `200` ou `404` |
| `GET` | `/health` | Health check | — | `200` |

### 3.5 Saga Dashboard (`SagaDashboard.Api`, opcional)

| Método | Rota | Descrição | Request | Response |
|---|---|---|---|---|
| `GET` | `/sagas/{correlationId}` | Retorna status agregado + timeline de eventos da saga | — | `200` `{ correlationId, orderId, currentStep, status, eventsTimeline: [...] }` |
| `GET` | `/sagas?orderId=` | Busca saga por `orderId` | query | `200` |
| `GET` | `/health` | Health check | — | `200` |

---

## 4. Documentos relacionados

- [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) — arquitetura de referência.
- [PRD.md](./PRD.md) — requisitos.
- [SDD.md](./SDD.md) — design técnico detalhado.
- [TASKS.md](./TASKS.md) — backlog de implementação.
