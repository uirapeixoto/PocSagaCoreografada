# POC — Saga Coreografada com Kafka em .NET

> Esquema de arquitetura para uma prova de conceito da jornada de e-commerce (pedido → pagamento → estoque → envio) descrita no artigo ["Saga Coreografada na Prática"](https://eduplatform.com.br/articles/saga-coreografada-na-pratica-como-orquestrar-sem-orquestrador-usando-eventos), implementada com Apache Kafka e .NET 8.

O artigo usa exemplos em Node.js e deixa Kafka/RabbitMQ como opções equivalentes. Este documento traduz a mesma jornada, os mesmos nomes de evento e o mesmo contrato para uma stack .NET com Kafka, que é o broker que você já usa no dia a dia.

---

## 1. Cenário da POC

Mesma jornada do artigo, com 4 serviços autônomos que só se comunicam via eventos — nenhuma chamada síncrona entre eles durante a saga:

| Serviço | Evento(s) consumido(s) | Evento(s) publicado(s) |
|---|---|---|
| **Order Service** (Pedido) | `PaymentFailed`, `PaymentRefunded`, `ShipmentFailed` | `OrderCreated`, `OrderCancelled` |
| **Payment Service** (Pagamento) | `OrderCreated`, `StockRejected` | `PaymentApproved`, `PaymentRefunded`, `PaymentFailed` |
| **Stock Service** (Estoque) | `PaymentApproved` | `StockReserved`, `StockRejected` |
| **Shipping Service** (Envio) | `StockReserved` | `ShipmentScheduled`, `ShipmentFailed` |

Cada serviço é dono do seu banco (**Database per Service**) e só conhece os eventos que consome e os que produz — a "orquestração" emerge do comportamento coletivo do sistema, como o artigo define.

### 1.1 Fluxo feliz

```mermaid
sequenceDiagram
    participant O as Order Service
    participant K as Kafka
    participant P as Payment Service
    participant S as Stock Service
    participant E as Shipping Service

    O->>K: OrderCreated
    K->>P: consome OrderCreated
    P->>K: PaymentApproved
    K->>S: consome PaymentApproved
    S->>K: StockReserved
    K->>E: consome StockReserved
    E->>K: ShipmentScheduled
```

### 1.2 Fluxo de compensação (estoque indisponível)

```mermaid
sequenceDiagram
    participant O as Order Service
    participant K as Kafka
    participant P as Payment Service
    participant S as Stock Service

    O->>K: OrderCreated
    K->>P: consome OrderCreated
    P->>K: PaymentApproved
    K->>S: consome PaymentApproved
    S->>K: StockRejected
    K->>P: consome StockRejected
    P->>P: paymentGateway.refund(...)
    P->>K: PaymentRefunded
    K->>O: consome PaymentRefunded
    O->>O: OrderCancelled
```

Exatamente como o artigo descreve: não existe um orquestrador dizendo "se o estoque falhar, reembolse o pagamento" — é o **Payment Service** que está inscrito em `StockRejected` e decide, sozinho, disparar o próprio reembolso. Cada compensação é um elo reverso da cadeia original.

---

## 2. Contrato de evento

Mesmo formato de envelope proposto no artigo — `eventId`, `eventType`, `version`, `occurredAt`, `payload`, `metadata.correlationId`:

```json
{
  "eventId": "b3f1c2e4-9a3d-4e2a-8b41-0f9e2c1a7d55",
  "eventType": "OrderCreated",
  "version": 1,
  "occurredAt": "2026-08-19T14:32:00Z",
  "payload": {
    "orderId": "ord-9911",
    "customerId": "cust-4321",
    "items": [{ "sku": "SKU-001", "quantity": 2, "price": 59.90 }],
    "totalAmount": 119.80
  },
  "metadata": {
    "correlationId": "saga-77f0-order-9911",
    "sourceService": "order-service"
  }
}
```

Em C#, o envelope genérico fica assim (usado por todos os serviços, com `TPayload` variando):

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

**Boas práticas do artigo, aplicadas ao design:**
- Nomes de evento no passado (`OrderCreated`, não `CreateOrder`).
- `eventId` + `version` sempre presentes — versionamento explícito de contrato.
- `payload` carrega fatos de negócio mínimos, nunca a entidade completa.
- `correlationId` propagado em **todos** os eventos de uma mesma saga — é o elo usado para reconstruir a timeline completa depois.

---

## 3. Tópicos Kafka (um por tipo de evento)

| Tópico | Partições | Chave | Produzido por | Consumido por |
|---|---|---|---|---|
| `order.created` | 3 | `orderId` | Order Service | Payment Service |
| `order.cancelled` | 3 | `orderId` | Order Service | — (terminal) |
| `payment.approved` | 3 | `orderId` | Payment Service | Stock Service |
| `payment.refunded` | 3 | `orderId` | Payment Service | Order Service |
| `payment.failed` | 3 | `orderId` | Payment Service | Order Service (mesmo tratamento de `refunded`: cancela o pedido) |
| `stock.reserved` | 3 | `orderId` | Stock Service | Shipping Service |
| `stock.rejected` | 3 | `orderId` | Stock Service | Payment Service |
| `shipment.scheduled` | 3 | `orderId` | Shipping Service | Order Service (fecha a saga) |
| `shipment.failed` | 3 | `orderId` | Shipping Service | Order Service |
| `<topico>.dlq` (um por tópico acima) | 1 | `orderId` | — | consumidor original (retry manual) |

`orderId` como chave de partição garante que todos os eventos de uma mesma saga cheguem **ordenados** dentro da mesma partição — importante porque, ao contrário do RabbitMQ (roteamento via exchange), no Kafka a ordenação só é garantida dentro de uma partição.

---

## 4. Bibliotecas .NET recomendadas

| Biblioteca | Uso | Por quê |
|---|---|---|
| **Confluent.Kafka** | Cliente base (producer/consumer) | Wrapper oficial sobre `librdkafka`, base de fato para qualquer integração .NET + Kafka. |
| **KafkaFlow** | Abstração sobre `Confluent.Kafka` | Open-source .NET, com middlewares (retry, DLQ, log), roteamento por `eventType` e DI nativa — reduz bastante o boilerplate de configurar producers/consumers tipados para cada um dos tópicos da tabela acima. |
| **MediatR** | CQRS interno de cada serviço | Mesmo padrão que você já usa no BMG: o consumer Kafka publica um `Command`/`Notification`, tratado pela camada de Application. |
| **Confluent.SchemaRegistry.Serdes.Avro** ou **JsonSchema.Serdes** (opcional) | Schema Registry | O artigo recomenda explicitamente um schema registry (Avro/Protobuf/JSON Schema) para evitar breaking changes silenciosos no contrato — vale demonstrar isso na POC. |
| **Polly** | Resiliência (retry/circuit breaker) | Para chamadas ao gateway de pagamento e a downstream dentro dos handlers. |
| **EFCore (Npgsql)** | Persistência + tabela de eventos processados | `DbContext` grava o efeito colateral e o registro de idempotência na mesma transação. |
| **OpenTelemetry (.NET SDK) + OTLP exporter** | Tracing distribuído | O artigo cita isso como a peça central de observabilidade em coreografia: propagar contexto de trace entre publish/consume, ligando spans de serviços diferentes numa única árvore. |
| **Serilog** | Logs estruturados | Logar `correlationId` em todo evento processado/publicado — essencial para reconstruir a timeline de uma saga específica, como o artigo enfatiza na seção de observabilidade. |

---

## 5. Configurações necessárias no broker

### 5.1 Tópicos
```
cleanup.policy=delete
retention.ms=604800000        # 7 dias — dá margem para replay durante a demo
min.insync.replicas=1         # 2+ em produção com replication.factor=3
```

### 5.2 Producer (todos os serviços)
```
acks=all
enable.idempotence=true
retries=int.max
max.in.flight.requests.per.connection=5
linger.ms=5
compression.type=snappy
```

### 5.3 Consumer (por serviço, com group.id próprio)
```
group.id=<nome-do-servico>-consumer-group   # ex: payment-service-consumer-group
enable.auto.commit=false                    # commit manual após efeito colateral + idempotência gravados
auto.offset.reset=earliest
isolation.level=read_committed
max.poll.interval.ms=300000
```

`enable.idempotence=true` no producer evita duplicação por retry de rede; a tabela de **eventos processados** (seção 6) evita duplicação por reentrega do broker (garantia at-least-once) — as duas camadas são complementares, exatamente como o artigo descreve.

---

## 6. Idempotência — traduzindo o padrão do artigo para .NET

O artigo propõe uma tabela de eventos processados indexada por `eventId`, verificada antes de qualquer efeito colateral. Em C#, isso vira um `IPipelineBehavior<TRequest, TResponse>` do MediatR (mesmo padrão de behaviors que você já usa):

```csharp
public sealed class IdempotencyBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IEventCommand
{
    private readonly IProcessedEventsRepository _processedEvents;

    public IdempotencyBehavior(IProcessedEventsRepository processedEvents)
        => _processedEvents = processedEvents;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (await _processedEvents.ExistsAsync(request.EventId, ct))
        {
            // log.Warn("Evento {EventId} já processado, ignorando.", request.EventId);
            return default!;
        }

        var response = await next();
        await _processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, ct);
        return response;
    }
}
```

Complementar (também citado no artigo): desenhar as operações para serem **naturalmente idempotentes** — ex.: `StockReserved` usa `orderId` como chave única na tabela de reservas, então reprocessar o mesmo evento não cria uma segunda reserva mesmo se a checagem de `eventId` falhar por algum motivo.

---

## 7. Arquitetura de cada serviço (Clean Architecture + CQRS)

```mermaid
flowchart TB
    subgraph Presentation
        API[API - endpoints REST]
        Worker[BackgroundService - Kafka Consumer via KafkaFlow]
    end
    subgraph Application
        Commands[Commands / Handlers - MediatR]
        Behaviors[Pipeline Behaviors: Idempotency, Logging, Validation]
    end
    subgraph Domain
        Aggregates[Agregados / Entidades]
        DomainEvents[Domain Events]
    end
    subgraph Infrastructure
        Repo[Repositórios - EF Core]
        ProcessedEvents[(Tabela: processed_events)]
        Outbox[(Tabela: outbox_messages)]
        OutboxPublisher[Outbox Publisher - IHostedService]
        KafkaProducer[Kafka Producer - KafkaFlow]
    end

    API --> Commands
    Worker --> Commands
    Commands --> Behaviors --> Aggregates
    Commands --> Repo --> Aggregates
    Commands --> ProcessedEvents
    Aggregates --> DomainEvents --> Outbox
    Outbox --> OutboxPublisher --> KafkaProducer
```

**Fluxo ao consumir um evento (ex: Payment Service recebendo `OrderCreated`):**

1. `Worker` recebe a mensagem via KafkaFlow, desserializa para `EventEnvelope<OrderCreatedPayload>`.
2. Publica um `Command` via MediatR (ex: `ApprovePaymentCommand`).
3. `IdempotencyBehavior` checa `processed_events` pelo `eventId` — se já processado, curto-circuita e faz `ack`.
4. Handler chama o gateway de pagamento (com Polly para retry), grava o resultado no banco, grava o `eventId` em `processed_events` e grava o evento de saída (`PaymentApproved` ou `PaymentFailed`) na tabela `outbox_messages` — **tudo na mesma transação**.
5. `OutboxPublisher` (hosted service em background) lê a `outbox_messages`, publica no Kafka com `acks=all`, marca como enviado.
6. Só então o `Worker` faz `commit` do offset do consumer.

Isso resolve, na prática, os dois riscos que o artigo aponta: perda de evento por dual-write (via Outbox) e duplicação por reentrega (via idempotência).

---

## 8. Estrutura de pastas (por serviço)

Estrutura para `Payment.Service` — replicar para `Order.Service`, `Stock.Service` e `Shipping.Service`:

```
Payment.Service/
├── src/
│   ├── Payment.Api/                     # health check, consulta de status
│   ├── Payment.Worker/                  # Kafka Consumer Host (KafkaFlow)
│   │   └── Consumers/
│   │       ├── OrderCreatedConsumer.cs
│   │       └── StockRejectedConsumer.cs
│   ├── Payment.Application/
│   │   ├── Commands/
│   │   │   ├── ApprovePayment/
│   │   │   └── RefundPayment/
│   │   └── Common/Behaviors/
│   │       └── IdempotencyBehavior.cs
│   ├── Payment.Domain/
│   │   ├── Aggregates/Payment.cs
│   │   └── Events/ (PaymentApprovedDomainEvent, PaymentRefundedDomainEvent, PaymentFailedDomainEvent)
│   └── Payment.Infrastructure/
│       ├── Persistence/
│       │   ├── PaymentDbContext.cs
│       │   ├── ProcessedEvents/ProcessedEventsRepository.cs
│       │   └── Outbox/ (OutboxMessage.cs, OutboxPublisherService.cs)
│       └── Messaging/
│           ├── KafkaProducerService.cs
│           └── KafkaConsumerSetup.cs
├── tests/
│   ├── Payment.UnitTests/
│   └── Payment.IntegrationTests/        # Testcontainers + Kafka
└── docker/Dockerfile
```

Regra de dependência de sempre: `Domain` não depende de nada; `Application` depende só de `Domain`; `Infrastructure` implementa interfaces definidas nas camadas internas; `Api`/`Worker` compõem tudo via DI.

---

## 9. Observabilidade — o ponto mais delicado, segundo o artigo

O artigo é explícito: sem orquestrador central, não existe "dono" natural do fluxo, e isso torna difícil responder "em que etapa está o pedido 9911?". Para a POC, vale demonstrar as três táticas que ele propõe:

1. **`correlationId` em todo evento** — já coberto pelo `EventMetadata`.
2. **Tracing distribuído com OpenTelemetry** — propagar o `traceparent` no header da mensagem Kafka entre publish e consume, ligando os spans de todos os 4 serviços numa árvore só (visualizável no Jaeger/Zipkin, se quiser incluir no compose).
3. **"Saga dashboard" (serviço observador)** — um 5º serviço, **somente leitura**, que consome todos os tópicos apenas para materializar o status agregado de cada `correlationId` numa tabela de projeção (`saga_status`). Não participa da lógica de negócio, só documenta o que está acontecendo. É opcional para o MVP da POC, mas é o componente mais didático para mostrar visualmente o andamento da saga durante a demo — e o artigo observa que isso é tão comum que muitas coreografias "reais" acabam tendo esse componente central de leitura sem que isso invalide o padrão.

---

## 10. `docker-compose.yml` — ambiente Kafka para a POC

Kafka em modo **KRaft** (sem Zookeeper), Schema Registry e Kafka UI para acompanhar os tópicos da seção 3 durante a demo:

```yaml
version: "3.8"

networks:
  saga-net:
    driver: bridge

volumes:
  kafka-data:
  postgres-order-data:
  postgres-payment-data:
  postgres-stock-data:
  postgres-shipping-data:

services:
  kafka:
    image: confluentinc/cp-kafka:7.6.1
    hostname: kafka
    container_name: kafka
    ports:
      - "9092:9092"
      - "29092:29092"
    environment:
      KAFKA_NODE_ID: 1
      KAFKA_PROCESS_ROLES: broker,controller
      KAFKA_CONTROLLER_QUORUM_VOTERS: "1@kafka:29093"
      KAFKA_LISTENERS: "PLAINTEXT://kafka:29092,CONTROLLER://kafka:29093,PLAINTEXT_HOST://0.0.0.0:9092"
      KAFKA_ADVERTISED_LISTENERS: "PLAINTEXT://kafka:29092,PLAINTEXT_HOST://localhost:9092"
      KAFKA_LISTENER_SECURITY_PROTOCOL_MAP: "CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT,PLAINTEXT_HOST:PLAINTEXT"
      KAFKA_CONTROLLER_LISTENER_NAMES: "CONTROLLER"
      KAFKA_INTER_BROKER_LISTENER_NAME: "PLAINTEXT"
      CLUSTER_ID: "saga-poc-cluster-01"
      KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR: 1
      KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR: 1
      KAFKA_TRANSACTION_STATE_LOG_MIN_ISR: 1
      KAFKA_AUTO_CREATE_TOPICS_ENABLE: "false"
      KAFKA_NUM_PARTITIONS: 3
    volumes:
      - kafka-data:/var/lib/kafka/data
    networks:
      - saga-net
    healthcheck:
      test: ["CMD", "kafka-broker-api-versions", "--bootstrap-server", "kafka:29092"]
      interval: 10s
      timeout: 10s
      retries: 10

  schema-registry:
    image: confluentinc/cp-schema-registry:7.6.1
    hostname: schema-registry
    container_name: schema-registry
    depends_on:
      kafka:
        condition: service_healthy
    ports:
      - "8081:8081"
    environment:
      SCHEMA_REGISTRY_HOST_NAME: schema-registry
      SCHEMA_REGISTRY_KAFKASTORE_BOOTSTRAP_SERVERS: "kafka:29092"
      SCHEMA_REGISTRY_LISTENERS: "http://0.0.0.0:8081"
    networks:
      - saga-net

  kafka-ui:
    image: provectuslabs/kafka-ui:latest
    container_name: kafka-ui
    depends_on:
      kafka:
        condition: service_healthy
    ports:
      - "8080:8080"
    environment:
      KAFKA_CLUSTERS_0_NAME: saga-poc
      KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS: "kafka:29092"
      KAFKA_CLUSTERS_0_SCHEMAREGISTRY: "http://schema-registry:8081"
    networks:
      - saga-net

  kafka-topics-init:
    image: confluentinc/cp-kafka:7.6.1
    container_name: kafka-topics-init
    depends_on:
      kafka:
        condition: service_healthy
    entrypoint: ["/bin/sh", "-c"]
    command: |
      "
      for topic in order.created order.cancelled payment.approved payment.refunded payment.failed stock.reserved stock.rejected shipment.scheduled shipment.failed; do
        kafka-topics --bootstrap-server kafka:29092 --create --if-not-exists --topic $$topic --partitions 3 --replication-factor 1 --config retention.ms=604800000
      done &&
      for topic in order.created.dlq payment.approved.dlq stock.reserved.dlq shipment.scheduled.dlq; do
        kafka-topics --bootstrap-server kafka:29092 --create --if-not-exists --topic $$topic --partitions 1 --replication-factor 1
      done
      "
    networks:
      - saga-net

  postgres-order:
    image: postgres:16-alpine
    container_name: postgres-order
    environment:
      POSTGRES_DB: order_db
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5433:5432"
    volumes:
      - postgres-order-data:/var/lib/postgresql/data
    networks:
      - saga-net

  postgres-payment:
    image: postgres:16-alpine
    container_name: postgres-payment
    environment:
      POSTGRES_DB: payment_db
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5434:5432"
    volumes:
      - postgres-payment-data:/var/lib/postgresql/data
    networks:
      - saga-net

  postgres-stock:
    image: postgres:16-alpine
    container_name: postgres-stock
    environment:
      POSTGRES_DB: stock_db
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5435:5432"
    volumes:
      - postgres-stock-data:/var/lib/postgresql/data
    networks:
      - saga-net

  postgres-shipping:
    image: postgres:16-alpine
    container_name: postgres-shipping
    environment:
      POSTGRES_DB: shipping_db
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5436:5432"
    volumes:
      - postgres-shipping-data:/var/lib/postgresql/data
    networks:
      - saga-net
```

**Notas:**
- `kafka-topics-init` cria os 9 tópicos de evento + 4 DLQs da seção 3 e sai — `AUTO_CREATE_TOPICS_ENABLE=false` de propósito, para controlar partições/retention por tópico.
- Cada serviço com seu próprio Postgres (portas diferentes no host) reforça visualmente o Database per Service.
- Kafka UI em `http://localhost:8080` é o ponto mais didático da demo: dá para acompanhar ao vivo os eventos chegando em cada tópico conforme a saga avança — inclusive útil para reproduzir na prática a dificuldade de rastreabilidade que o artigo menciona, antes de introduzir o `correlationId`/dashboard de observação.

---

## 11. Roteiro sugerido para a demonstração

1. Subir o compose, validar os 9 tópicos + 4 DLQs no Kafka UI.
2. Implementar `Order.Service` (API `POST /orders` → grava pedido → Outbox → `OrderCreated`).
3. Implementar `Payment.Service` (consome `OrderCreated` e `StockRejected`; publica `PaymentApproved`/`PaymentFailed`/`PaymentRefunded`).
4. Implementar `Stock.Service` (consome `PaymentApproved`; publica `StockReserved`/`StockRejected`).
5. Implementar `Shipping.Service` (consome `StockReserved`; publica `ShipmentScheduled`/`ShipmentFailed`).
6. `Order.Service` volta a consumir `PaymentRefunded`/`ShipmentFailed` para fechar o ciclo com `OrderCancelled`.
7. **Demo 1 — fluxo feliz:** criar um pedido e acompanhar os eventos passando pelos 4 tópicos no Kafka UI.
8. **Demo 2 — compensação:** forçar `StockRejected` (ex: item sem estoque) e mostrar o Payment Service reagindo sozinho com o reembolso, sem nenhum orquestrador dizendo o que fazer.
9. **Demo 3 (opcional, mais avançada):** derrubar o `Payment Service` no meio do processamento, subir de novo, e mostrar que o evento é reentregue mas a tabela `processed_events` evita duplicar a cobrança — o mesmo tipo de cenário que você já resolveu com deduplicação de consumer no BMG.
10. **Demo 4 (opcional):** ligar o serviço observador (dashboard de saga) e mostrar a projeção do status por `correlationId`, ilustrando a seção de observabilidade do artigo.
