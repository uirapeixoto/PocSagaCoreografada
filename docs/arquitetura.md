# Arquitetura — POC Saga Coreografada com Kafka em .NET 8

## 📋 Sumário Executivo

Esta POC implementa uma **saga coreografada** sem orquestrador central para uma jornada de e-commerce completa (pedido → pagamento → estoque → envio). Quatro serviços autônomos se comunicam **exclusivamente via eventos Kafka**, cada um gerenciando seu próprio banco de dados PostgreSQL.

**Stack:**
- **.NET 8** | **C# 13** (implicit usings, records, nullable-enabled)
- **Apache Kafka** (KRaft mode, 3 partições por tópico)
- **PostgreSQL** (um por serviço, migrações via EF Core)
- **MediatR** (CQRS interno) | **KafkaFlow** (abstração Kafka) | **Serilog** (logs estruturados)
- **Docker Compose** (Kafka, Postgres ×5, Kafka UI, serviços)

---

## 🏗️ Diagrama C4 — Nível 1: Contexto do Sistema

```mermaid
graph TB
    Client["👤 Cliente / Sistema Externo<br/>(REST HTTP)"]
    
    subgraph "POC Saga Coreografada"
        OrderAPI["🔵 Order API<br/>(Port 5101)"]
        PaymentAPI["🔵 Payment API<br/>(Port 5102)"]
        StockAPI["🔵 Stock API<br/>(Port 5103)"]
        ShippingAPI["🔵 Shipping API<br/>(Port 5104)"]
        DashboardAPI["🔵 SagaDashboard API<br/>(Port 5105)<br/>(Read-only)"]
        
        Kafka["📨 Apache Kafka<br/>(KRaft Mode, 3 brokers)"]
        
        OrderDB["🗄️ Postgres<br/>order_db"]
        PaymentDB["🗄️ Postgres<br/>payment_db"]
        StockDB["🗄️ Postgres<br/>stock_db"]
        ShippingDB["🗄️ Postgres<br/>shipping_db"]
        DashboardDB["🗄️ Postgres<br/>sagadashboard_db"]
    end
    
    Client -->|"POST /orders"| OrderAPI
    Client -->|"GET /payments/{id}<br/>GET /orders/{id}"| OrderAPI
    Client -->|"Observabilidade (leitura)"| DashboardAPI
    
    OrderAPI ---|"Publica/Consome<br/>eventos"| Kafka
    PaymentAPI ---|"Publica/Consome<br/>eventos"| Kafka
    StockAPI ---|"Publica/Consome<br/>eventos"| Kafka
    ShippingAPI ---|"Publica/Consome<br/>eventos"| Kafka
    DashboardAPI ---|"Consome<br/>(projeção)"| Kafka
    
    OrderAPI --> OrderDB
    PaymentAPI --> PaymentDB
    StockAPI --> StockDB
    ShippingAPI --> ShippingDB
    DashboardAPI --> DashboardDB
    
    style Client fill:#f0f0f0
    style Kafka fill:#fff3cd
    style OrderAPI fill:#cfe2ff
    style PaymentAPI fill:#cfe2ff
    style StockAPI fill:#cfe2ff
    style ShippingAPI fill:#cfe2ff
    style DashboardAPI fill:#d1ecf1
```

---

## 🐳 Diagrama C4 — Nível 2: Containers (Componentes Principais)

```mermaid
graph TB
    subgraph "Order Service"
        OA["📌 Order.Api<br/>(Minimal APIs)<br/>POST /orders<br/>GET /orders/{id}"]
        OW["⚙️ Order.Worker<br/>(Generic Host)<br/>Consumers"]
        OD["🗄️ OrderDbContext<br/>(EF Core + Npgsql)"]
        OI["📦 Order.Infrastructure<br/>Outbox + Repositories"]
        OApp["📋 Order.Application<br/>(MediatR Handlers)"]
    end
    
    subgraph "Payment Service"
        PA["📌 Payment.Api<br/>(Minimal APIs)<br/>GET /payments/{id}"]
        PW["⚙️ Payment.Worker<br/>(Generic Host)<br/>Consumers"]
        PD["🗄️ PaymentDbContext<br/>(EF Core + Npgsql)"]
        PI["📦 Payment.Infrastructure<br/>Outbox + Repositories"]
        PApp["📋 Payment.Application<br/>(MediatR Handlers)"]
    end
    
    subgraph "Stock Service"
        SA["📌 Stock.Api<br/>(Minimal APIs)<br/>GET /stocks/{sku}"]
        SW["⚙️ Stock.Worker<br/>(Generic Host)<br/>Consumers"]
        SD["🗄️ StockDbContext<br/>(EF Core + Npgsql)"]
        SI["📦 Stock.Infrastructure<br/>Outbox + Repositories"]
        SApp["📋 Stock.Application<br/>(MediatR Handlers)"]
    end
    
    subgraph "Shipping Service"
        SHA["📌 Shipping.Api<br/>(Minimal APIs)<br/>GET /shipments/{id}"]
        SHW["⚙️ Shipping.Worker<br/>(Generic Host)<br/>Consumers"]
        SHD["🗄️ ShippingDbContext<br/>(EF Core + Npgsql)"]
        SHI["📦 Shipping.Infrastructure<br/>Outbox + Repositories"]
        SHApp["📋 Shipping.Application<br/>(MediatR Handlers)"]
    end
    
    subgraph "SagaDashboard Service (Read-Only)"
        DA["📌 SagaDashboard.Api<br/>(Minimal APIs)<br/>GET /sagas/{correlationId}<br/>GET /sagas/status"]
        DW["⚙️ SagaDashboard.Worker<br/>(Consumer Projeção)"]
        DD["🗄️ SagaDashboardDbContext<br/>(Projeção)"]
    end
    
    subgraph "Shared"
        SC["📚 Shared.Contracts<br/>EventEnvelope<br/>Event Payloads<br/>Topics Constants"]
        SM["🔌 Shared.Infrastructure<br/>Outbox Pattern<br/>Idempotency (ProcessedEvents)<br/>KafkaFlow Config"]
    end
    
    subgraph "Message Broker"
        Kafka["📨 Apache Kafka<br/>(KRaft Mode)<br/>Topics:<br/>order.*, payment.*<br/>stock.*, shipment.*"]
    end
    
    OA --> OI
    OW --> OI
    OApp --> OI
    OI --> OD
    OW ---|"Reads/Writes"| Kafka
    OA ---|"Reads/Writes"| Kafka
    
    PA --> PI
    PW --> PI
    PApp --> PI
    PI --> PD
    PW ---|"Reads/Writes"| Kafka
    
    SA --> SI
    SW --> SI
    SApp --> SI
    SI --> SD
    SW ---|"Reads/Writes"| Kafka
    
    SHA --> SHI
    SHW --> SHI
    SHApp --> SHI
    SHI --> SHD
    SHW ---|"Reads/Writes"| Kafka
    
    DA --> DD
    DW ---|"Reads only"| Kafka
    
    OApp ---|"usa"| SC
    PApp ---|"usa"| SC
    SApp ---|"usa"| SC
    SHApp ---|"usa"| SC
    
    OW ---|"usa"| SM
    PW ---|"usa"| SM
    SW ---|"usa"| SM
    SHW ---|"usa"| SM
    DW ---|"usa"| SM
    
    style Kafka fill:#fff3cd
    style SC fill:#e7d4f5
    style SM fill:#e7d4f5
```

---

## 🔄 Diagrama C4 — Nível 3: Componentes Internos (Backend Example: Order Service)

```mermaid
graph TB
    subgraph "Order.Api"
        E1["Endpoints<br/>(Minimal APIs)"]
        E1 -->|"Injeção DI"| MED["MediatR"]
    end
    
    subgraph "Order.Application"
        CMD["Commands<br/>CreateOrderCommand<br/>CancelOrderCommand"]
        QRY["Queries<br/>GetOrderQuery"]
        HND["Handlers<br/>(IRequestHandler)"]
        CMD --> HND
        QRY --> HND
    end
    
    subgraph "Order.Infrastructure"
        REP["Repositories<br/>IOrderRepository<br/>(EF Core impl)"]
        OUT["Outbox Pattern<br/>IOutboxRepository<br/>OutboxMessage<br/>OutboxPublisherService"]
        EF["EF Core DbContext<br/>OrderDbContext"]
        REP --> EF
        OUT --> EF
    end
    
    subgraph "Order.Domain"
        AGG["Aggregates<br/>Order (entity)<br/>OrderStatus (enum)<br/>Static factories"]
    end
    
    subgraph "Shared"
        ENV["EventEnvelope<T><br/>EventMetadata"]
        IDP["IdempotencyBehavior<TReq,TResp><br/>(MediatR Pipeline)"]
        PUB["IEventPublisher<br/>(Kafka via KafkaFlow)"]
    end
    
    E1 --> MED
    MED --> HND
    HND --> REP
    HND --> AGG
    HND --> OUT
    OUT ---|"Enqueue evento<br/>(mesma TX)"| ENV
    OUT --> EF
    EF ---|"Background Service<br/>drena outbox"| PUB
    HND ---|"Idempotência"| IDP
    
    style AGG fill:#fff5e6
    style ENV fill:#e7d4f5
    style EF fill:#d1ecf1
    style PUB fill:#fff3cd
```

---

## 📡 Fluxo de Requisição Típica (Happy Path)

```mermaid
sequenceDiagram
    participant Client
    participant OrdAPI as Order.Api
    participant OrdApp as Order.Application
    participant OrdInfra as Order.Infrastructure
    participant OrdDB as Postgres<br/>(Order)
    participant Kafka as Apache Kafka
    participant PayApp as Payment.Application
    participant PayInfra as Payment.Infrastructure
    participant PayDB as Postgres<br/>(Payment)

    Client->>OrdAPI: POST /orders {items, total}
    OrdAPI->>OrdApp: send(CreateOrderCommand)
    
    Note over OrdApp: MediatR Pipeline<br/>1. Logging<br/>2. Idempotency (skip if processed)
    
    OrdApp->>OrdInfra: orderRepo.Add(order)<br/>outbox.Enqueue(OrderCreated)
    
    Note over OrdInfra: ✅ DB Transaction (ACID)<br/>- Insert order (status=PENDING)<br/>- Insert outbox row (OrderCreated event)
    
    OrdInfra->>OrdDB: COMMIT
    OrdAPI->>Client: 201 {orderId}
    
    Note over OrdInfra: Background Service (Order.Worker)
    OrdInfra->>Kafka: Kafka.PublishAsync(OrderCreated)
    
    Kafka->>PayInfra: message consumed
    PayInfra->>PayApp: send(ApprovePaymentCommand)
    
    Note over PayApp: Idempotency check: eventId? YES → skip<br/>NO → process
    
    PayApp->>PayInfra: paymentRepo.Add(payment)<br/>outbox.Enqueue(PaymentApproved)
    PayInfra->>PayDB: COMMIT
    
    PayInfra->>Kafka: Kafka.PublishAsync(PaymentApproved)
    Kafka->>Kafka: offset committed ✅
```

---

## 🔀 Fluxo de Compensação (Estoque Indisponível)

```mermaid
sequenceDiagram
    participant OrdService as Order Service
    participant Kafka as Kafka
    participant PayService as Payment Service
    participant StockService as Stock Service

    OrdService->>Kafka: OrderCreated
    Kafka->>PayService: consome
    PayService->>Kafka: PaymentApproved
    
    Kafka->>StockService: consome
    StockService->>Kafka: StockRejected ❌
    
    Kafka->>PayService: consome StockRejected
    Note over PayService: ⚠️ Compensação:<br/>Refund via gateway<br/>Publica PaymentRefunded
    PayService->>Kafka: PaymentRefunded
    
    Kafka->>OrdService: consome PaymentRefunded
    Note over OrdService: ⚠️ Cancela pedido<br/>(status = CANCELLED)
    OrdService->>Kafka: OrderCancelled
```

---

## 🎯 Responsabilidades por Serviço

### **Order Service** (Entrada)
| Camada | Responsabilidade |
|--------|------------------|
| **Api** | Minimal API: `POST /orders` (criar pedido) + `GET /orders/{id}` (ler) |
| **Application** | `CreateOrderCommand` → cria aggregate, persiste, enfileira `OrderCreated` |
| **Domain** | `Order` aggregate: Order.Create(...), métodos imutáveis |
| **Infrastructure** | Outbox + Repository + DbContext Postgres |
| **Worker** | Consome `PaymentFailed`, `PaymentRefunded`, `ShipmentFailed` → cancela pedido ou marca como enviado |

**Tópicos envolvidos:**
- ✍️ Publica: `order.created`, `order.cancelled`
- 👂 Consome: `payment.failed`, `payment.refunded`, `shipment.failed`, `shipment.scheduled`

---

### **Payment Service** (Processamento de Pagamento)
| Camada | Responsabilidade |
|--------|------------------|
| **Api** | Minimal API: `GET /payments/{id}` (ler status do pagamento) |
| **Application** | `ApprovePaymentCommand` (após `OrderCreated`) + `RefundPaymentCommand` (após `StockRejected`) |
| **Domain** | `Payment` aggregate: PaymentStatus (Pending → Approved/Failed/Refunded) |
| **Infrastructure** | Outbox + Repository + DbContext Postgres |
| **Worker** | Consome `OrderCreated` e `StockRejected`; aplica regras de pagamento |

**Tópicos envolvidos:**
- ✍️ Publica: `payment.approved`, `payment.failed`, `payment.refunded`
- 👂 Consome: `order.created`, `stock.rejected`

---

### **Stock Service** (Reserva de Estoque)
| Camada | Responsabilidade |
|--------|------------------|
| **Api** | Minimal API: `GET /stocks/{sku}` (consultar disponibilidade) |
| **Application** | `ReserveStockCommand` (após `PaymentApproved`) |
| **Domain** | `StockItem` aggregate: quantidade disponível, reservas |
| **Infrastructure** | Outbox + Repository + DbContext Postgres |
| **Worker** | Consome `PaymentApproved`; valida SKUs/qtd; publica resultado |

**Tópicos envolvidos:**
- ✍️ Publica: `stock.reserved`, `stock.rejected`
- 👂 Consome: `payment.approved`

---

### **Shipping Service** (Agendamento de Envio)
| Camada | Responsabilidade |
|--------|------------------|
| **Api** | Minimal API: `GET /shipments/{id}` (rastrear shipment) |
| **Application** | `ScheduleShipmentCommand` (após `StockReserved`) |
| **Domain** | `Shipment` aggregate: ShipmentStatus (Scheduled → Delivered/Failed) |
| **Infrastructure** | Outbox + Repository + DbContext Postgres |
| **Worker** | Consome `StockReserved`; agenda envio; publica sucesso/falha |

**Tópicos envolvidos:**
- ✍️ Publica: `shipment.scheduled`, `shipment.failed`
- 👂 Consome: `stock.reserved`

---

### **SagaDashboard Service** (Observabilidade)
| Responsabilidade |
|------------------|
| **Read-Only Projetion:** consome ALL eventos (9 tópicos) |
| **Worker:** projeta `SagaStatusProjection` = correlationId + timeline de eventos |
| **Api:** `GET /sagas/{correlationId}` → retorna status completo da saga (Order → Payment → Stock → Shipping) |
| **Sem outbox:** apenas lê do Kafka, grava em Postgres próprio |

---

## 📊 Tópicos Kafka e Fluxo de Eventos

| Tópico | Partições | Chave | Produtor | Consumidor |
|--------|-----------|-------|----------|-----------|
| `order.created` | 3 | `orderId` | Order Service | Payment Service |
| `payment.approved` | 3 | `orderId` | Payment Service | Stock Service |
| `payment.refunded` | 3 | `orderId` | Payment Service | Order Service |
| `payment.failed` | 3 | `orderId` | Payment Service | Order Service |
| `stock.reserved` | 3 | `orderId` | Stock Service | Shipping Service, SagaDashboard |
| `stock.rejected` | 3 | `orderId` | Stock Service | Payment Service, SagaDashboard |
| `shipment.scheduled` | 3 | `orderId` | Shipping Service | Order Service, SagaDashboard |
| `shipment.failed` | 3 | `orderId` | Shipping Service | Order Service, SagaDashboard |
| `order.cancelled` | 3 | `orderId` | Order Service | SagaDashboard |

**Nota:** Chave de partição = `orderId` → garante **ordenação causal** de todos os eventos de uma saga na mesma partição.

---

## 🔐 Padrões Arquiteturais Implementados

### 1. **Clean Architecture** (por serviço)
```
Domain
  ↑
Application (MediatR)
  ↑
Infrastructure (EF Core, Repositories)
  ↑
Api (Endpoints)
  ↑
Worker (Consumers)
```
- **Dependência unidirecional:** Domain ← Application ← Infrastructure ← Api/Worker
- **Domain (entidades/agregados):** livre de frameworks
- **Application:** lógica de caso de uso (MediatR Commands/Queries)
- **Infrastructure:** persistência, outbox, subscribers Kafka
- **Api/Worker:** entrada (HTTP ou eventos)

---

### 2. **Saga Coreografada** (sem orquestrador)
- Não há serviço central ditando o fluxo
- Cada serviço reage autonomamente a eventos que consome
- Compensação é descentralizada (ex: Payment refunda quando Stock rejeita)
- **Vantagem:** escalabilidade, sem SPOF
- **Desafio:** observabilidade (necessário correlationId em todos os eventos)

---

### 3. **Database per Service**
- Cada serviço gerencia seu PostgreSQL próprio
- **Vantagem:** autonomia, polyglot persistence (cada um poderia usar DB diferente)
- **Desafio:** queries cross-service requerem event sourcing ou projeção (SagaDashboard)

---

### 4. **Outbox Pattern** (Transactional Outbox)
```
TX {
  1. INSERT order
  2. INSERT outbox_message(OrderCreated event)
} COMMIT

→ Background Service (OutboxPublisherService) lê outbox
→ Publica via Kafka
→ DELETE outbox_message (após sucesso)
```
- **Benefício:** garante no-loss de eventos (atomicidade local)
- **Idempotência:** `eventId` único previne duplicatas mesmo se houver retry

---

### 5. **Idempotência via ProcessedEvents**
```csharp
// Antes de processar comando vindo do Kafka:
IF (processedEventsRepo.Contains(eventId))
  RETURN; // já processado, skip

// Processa
...

// Registra
processedEventsRepo.Add(new ProcessedEvent { EventId = eventId })
COMMIT;
```
- **Previne:** re-processamento de eventos em caso de retry (Kafka offset commit falha)

---

### 6. **CQRS (MediatR)**
- **Commands:** `CreateOrderCommand`, `ApprovePaymentCommand` (escrita)
- **Queries:** `GetOrderQuery`, `GetPaymentQuery` (leitura)
- **Handlers:** injetam `IOrderRepository`, executam lógica, retornam resultado
- **Pipeline Behaviors:** logging, idempotência, validação

---

### 7. **Event Envelope Tipado**
```csharp
public sealed record EventEnvelope<TPayload>(
    Guid EventId,
    string EventType,
    int Version,
    DateTimeOffset OccurredAt,
    TPayload Payload,
    EventMetadata Metadata);
```
- **EventId + Version:** versionamento explícito
- **Metadata.CorrelationId:** propaga em toda a saga (permite rastreamento)
- **Payload:** contém apenas fatos de negócio mínimos (não a entidade completa)

---

## 🛠️ Stack Técnico

### Dependências Principais (`Directory.Packages.props`)
```xml
<!-- Framework & Core -->
Microsoft.NET.Sdk (net8.0)

<!-- MediatR (CQRS) -->
MediatR, MediatR.Extensions.Microsoft.DependencyInjection

<!-- Kafka -->
KafkaFlow, KafkaFlow.Microsoft.DependencyInjection

<!-- EF Core + Npgsql -->
Microsoft.EntityFrameworkCore, Microsoft.EntityFrameworkCore.Tools
Npgsql, Npgsql.EntityFrameworkCore.PostgreSQL

<!-- Logs -->
Serilog, Serilog.AspNetCore

<!-- Testing -->
xUnit, FluentAssertions, Testcontainers (PostgreSQL, Kafka)
```

### Configuração de Desenvolvimento
- **Docker Compose:** Kafka (KRaft), PostgreSQL ×5, Kafka UI (`:8080`)
- **Migrações:** `dotnet ef migrations add` + `DbContext.EnsureCreatedAsync()` (startup)
- **Testes:** Unit (sem Docker) + Integration (com Testcontainers)

---

## 🔍 Fluxo Técnico: Do Pedido ao Envio (Tracing Completo)

```mermaid
graph LR
    A["1️⃣ POST /orders<br/>{items, total}"] --> B["2️⃣ Order.Api<br/>CreateOrderCommand"]
    B --> C["3️⃣ Order.Application<br/>Handler: Order.Create()"]
    C --> D["4️⃣ Order.Infrastructure<br/>TX: INSERT order + INSERT outbox"]
    D --> E["5️⃣ Response 201<br/>{orderId}"]
    
    E --> F["6️⃣ Order.Worker<br/>OutboxPublisher drena"]
    F --> G["7️⃣ Kafka.Publish<br/>order.created event"]
    
    G --> H["8️⃣ Payment.Worker<br/>consome order.created"]
    H --> I["9️⃣ Payment.Application<br/>ApprovePaymentCommand"]
    I --> J["🔟 Payment.Infrastructure<br/>TX: INSERT payment + INSERT outbox"]
    
    J --> K["1️⃣1️⃣ Kafka.Publish<br/>payment.approved"]
    K --> L["1️⃣2️⃣ Stock.Worker<br/>consome payment.approved"]
    L --> M["1️⃣3️⃣ Stock.Application<br/>ReserveStockCommand"]
    M --> N["1️⃣4️⃣ Stock.Infrastructure<br/>TX: UPDATE stock + INSERT outbox"]
    
    N --> O["1️⃣5️⃣ Kafka.Publish<br/>stock.reserved"]
    O --> P["1️⃣6️⃣ Shipping.Worker<br/>consome stock.reserved"]
    P --> Q["1️⃣7️⃣ Shipping.Application<br/>ScheduleShipmentCommand"]
    Q --> R["1️⃣8️⃣ Shipping.Infrastructure<br/>TX: INSERT shipment + INSERT outbox"]
    
    R --> S["1️⃣9️⃣ Kafka.Publish<br/>shipment.scheduled"]
    S --> T["2️⃣0️⃣ Order.Worker<br/>consome shipment.scheduled"]
    T --> U["2️⃣1️⃣ Order.Application<br/>MarkOrderShipped"]
    U --> V["✅ SAGA COMPLETA"]
    
    W["SagaDashboard.Worker<br/>Consome TODOS os eventos<br/>Projeta timeline"] -.-> V
    
    style A fill:#cfe2ff
    style V fill:#d4edda
    style W fill:#d1ecf1
```

---

## ⚙️ Configuração de Inicialização

### **Order.Api** (Port 5101)
```csharp
// Program.cs
builder.Services.AddOrderInfrastructure(configuration);  // EF Core, Repositories
builder.Services.AddMediatR(cfg => 
    cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommandHandler).Assembly));

// EF Migrations on startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await context.Database.MigrateAsync();
}
```

### **Order.Worker** (Generic Host)
```csharp
// Program.cs
builder.Services.AddOrderInfrastructure(configuration);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(...));
builder.Services.AddSagaKafka(configuration, new[]
{
    new KafkaConsumerRegistration
    {
        Topic = Topics.PaymentFailed,
        Handler = typeof(PaymentFailedConsumer)
    },
    new KafkaConsumerRegistration
    {
        Topic = Topics.PaymentRefunded,
        Handler = typeof(PaymentRefundedConsumer)
    },
    // ...
});
builder.Services.AddOutboxPublisher();  // Drena outbox continuamente
```

---

## 📈 Decisões Arquiteturais e Rationale

| Decisão | Razão |
|---------|-------|
| **Kafka (não RabbitMQ)** | Partições garantem ordem causal por `orderId`; persistent log (replay); stream processing nativo |
| **PostgreSQL (não SQLite)** | Multi-tenant production-ready; transações ACID robustas; ideal para Testcontainers em CI |
| **KafkaFlow (não Confluent.Kafka direto)** | Abstração DI-friendly; middleware (retry, DLQ); roteamento por `eventType` |
| **Outbox Pattern** | Evita evento perdido / banco sem atualização (atomicidade local) |
| **processedEventsRepository** | Coreografia é assíncrona; retry é obrigatório; previne duplicatas |
| **CorrelationId em Metadata** | Rastrear saga completa cross-service; essencial para debugging |
| **EF Core (não Dapper)** | Migrations versionadas; change tracking; relacionamentos tipados |
| **MediatR** | Desacopla handlers de endpoints; facilita testes; pipeline behaviors (logging, validation) |
| **SagaDashboard** | Read-only projeção: responde consultas sem bloquear serviços transacionais |

---

## 🚨 Pontos de Melhoria Estrutural

### 1. **Circuit Breaker** (Payment Gateway)
**Status:** Não implementado  
**Recomendação:** Integrar Polly com circuit breaker:
```csharp
var policy = Policy.Handle<HttpRequestException>()
    .CircuitBreaker(handledEventsAllowedBeforeBreaking: 3, durationOfBreak: TimeSpan.FromSeconds(30));

paymentGateway.ProcessPayment(...) // wrappado por policy
```

---

### 2. **Dead Letter Queue (DLQ)**
**Status:** Tópicos reservados mas não consumidos  
**Recomendação:** Worker alternativo que processa `*.dlq` com retry exponencial e alert

---

### 3. **Schema Registry** (Avro / JSON Schema)
**Status:** Contrato definido em `Shared.Contracts` (documentação), não registrado em broker  
**Recomendação:** Confluent Schema Registry ou Apicurio para validação de breaking changes

---

### 4. **Distributed Tracing** (OpenTelemetry)
**Status:** Logs estruturados com Serilog (CorrelationId)  
**Recomendação:** OpenTelemetry SDK + OTLP exporter (Jaeger/Tempo) para traces distribuídos (end-to-end latency)

---

### 5. **Idempotência Distribuída**
**Status:** ProcessedEvents por serviço (não compartilhado)  
**Recomendação:** Considerar cache distribuído (Redis) para `processedEventsRepository` se latência for crítica

---

### 6. **Monitoramento de Sagas Incompletas**
**Status:** SagaDashboard projeta, mas sem alertas  
**Recomendação:** Health check: "% de sagas que falharam nos últimos 5min" → Prometheus + Grafana

---

### 7. **Escalabilidade Horizontal**
**Status:** Cada serviço é instância única (docker-compose)  
**Recomendação:** Kubernetes com HPA (Horizontal Pod Autoscaler) baseado em latência Kafka

---

### 8. **Testes de Integração Ponta-a-Ponta**
**Status:** Testes unitários + integração por serviço (Testcontainers)  
**Recomendação:** Teste E2E: Cliente → Order.Api → Kafka → Payment → ... → Verificar SagaDashboard status

---

## 📝 Resumo Executivo Final

### ✅ O Que Esta Arquitetura Entrega

1. **Desacoplamento Total** → Serviços não sabem da existência um do outro (apenas eventos)
2. **Escalabilidade** → Cada serviço escala horizontalmente sem coordenação
3. **Resiliência** → Outbox garante no-loss; idempotência previne duplicatas
4. **Observabilidade** → CorrelationId em todos os eventos; SagaDashboard monitora
5. **Clean Code** → Domain Driven Design; CQRS; responsabilidades bem definidas

### ⚠️ Trade-offs e Limitações

1. **Consistência Eventual** → Tempo de convergência = latência Kafka + processamento
2. **Complexidade de Debug** → Rastrear falha requer seguir eventos cross-service
3. **Sem Transação Distribuída** → Se shipment falhar após payment aprovado, compensação é manual
4. **Kafka como SPOF** → Se broker cai, saga fica congelada (mitigue com replicação/quorum)

---

## 📚 Referências Internas

- [`poc-saga-coreografada-kafka-dotnet.md`](./poc-saga-coreografada-kafka-dotnet.md) — Especificação técnica (contrato de evento, tópicos)
- [`SDD.md`](./SDD.md) — Design de domínio + ADRs
- [`API-CONTRACTS.md`](./API-CONTRACTS.md) — Payloads de evento + Endpoints REST
- [`TASKS.md`](./TASKS.md) — Backlog e status de implementação
- [`RUNBOOK-caminho-feliz.md`](./RUNBOOK-caminho-feliz.md) — Como rodar localmente

---

**Versão:** 1.0  
**Data:** 2026-08-23  
**Autor:** Claude Code | Uirá Peixoto  
**Status:** Documento de Referência (Arquitetura Atual)
