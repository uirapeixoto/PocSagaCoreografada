# SDD — Software Design Document: POC Saga Coreografada com Kafka em .NET

> Design técnico detalhado para implementação. Complementa [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) (arquitetura de referência, mantida como fonte da verdade para diagramas de sequência, contrato de evento, tabela de tópicos e `docker-compose.yml`) e [PRD.md](./PRD.md) (requisitos). Este documento não repete o que já está definido lá — referencia e aprofunda.

---

## 1. Visão geral do sistema

4 serviços autônomos (Order, Payment, Stock, Shipping) + 1 serviço observador opcional (Saga Dashboard), comunicando-se exclusivamente via Kafka, cada um com seu próprio banco Postgres. Ver [arquitetura §1](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc) para o mapa serviço → eventos consumidos/publicados e os diagramas de sequência do fluxo feliz e de compensação.

### 1.1 Princípios de design

1. **Zero acoplamento síncrono entre serviços de negócio** — nenhuma chamada HTTP/gRPC de um serviço para outro durante a saga. Toda comunicação é assíncrona via Kafka.
2. **Cada serviço só conhece os eventos que consome e os que produz** — nenhum serviço tem conhecimento do fluxo completo da saga (isso é o que caracteriza coreografia vs. orquestração).
3. **At-least-once + idempotência**, não exactly-once — mais simples de operar e é o padrão realista em Kafka sem transações distribuídas complexas.
4. **Outbox pattern obrigatório** — nunca publicar no Kafka diretamente dentro do handler; sempre via tabela `outbox_messages` na mesma transação do efeito de negócio.
5. **Clean Architecture uniforme entre os 4 serviços** — mesma estrutura de pastas, para reduzir carga cognitiva ao navegar entre eles (ver [arquitetura §8](./poc-saga-coreografada-kafka-dotnet.md#8-estrutura-de-pastas-por-serviço)).

---

## 2. Decisões de arquitetura (ADRs resumidos)

| # | Decisão | Alternativas consideradas | Justificativa |
|---|---|---|---|
| ADR-01 | Kafka em modo KRaft (sem Zookeeper) | Kafka + Zookeeper | Reduz um componente de infra na POC; KRaft é o caminho recomendado pela Confluent desde 3.x. |
| ADR-02 | KafkaFlow como abstração sobre Confluent.Kafka | Confluent.Kafka puro; MassTransit; Rebus | KafkaFlow reduz boilerplate de producer/consumer tipado por tópico e tem middlewares nativos de retry/DLQ/log, mantendo Confluent.Kafka como base (sem trocar de ecossistema). |
| ADR-03 | MediatR como camada de Application em cada serviço | Chamada direta de serviços de aplicação sem mediator | Consistência com padrão já usado pelo time; permite pipeline behaviors (idempotência, logging, validação) de forma transversal. |
| ADR-04 | Outbox pattern (tabela `outbox_messages` + publisher em background) | Publicar direto no Kafka dentro do handler; Change Data Capture (Debezium) | Outbox transacional é mais simples de operar numa POC que CDC, e resolve o mesmo problema (dual-write) sem infra adicional. |
| ADR-05 | Idempotência via tabela `processed_events` indexada por `eventId` | Confiar apenas em `enable.idempotence=true` do producer | O producer idempotente evita duplicação por retry de *rede*; não evita reprocessamento por reentrega do *consumer* (rebalance, crash antes do commit). As duas camadas são complementares. |
| ADR-06 | Chave de partição = `orderId` em todos os tópicos | Sem chave (round-robin) | Garante ordenação de todos os eventos de uma mesma saga dentro da mesma partição — sem isso, eventos da mesma saga podem ser processados fora de ordem. |
| ADR-07 | `group.id` próprio por serviço, commit manual (`enable.auto.commit=false`) | Auto-commit | Commit só deve ocorrer após o efeito colateral + outbox estarem persistidos, senão há risco de perda de evento em caso de crash entre o consume e o processamento. |
| ADR-08 | Serviço observador (Saga Dashboard) como projeção read-only, não como orquestrador | Introduzir um orquestrador central (ex: Camunda/Temporal) | Manteria o sistema como coreografia pura; o dashboard só materializa estado, nunca decide o próximo passo — decisão de negócio continua nos 4 serviços de domínio. |
| ADR-09 | Postgres dedicado por serviço | Banco compartilhado | Reforça Database per Service; evita acoplamento por schema. |
| ADR-10 | DLQ manual (1 partição, sem retry automático na POC) | Retry automático com backoff exponencial via KafkaFlow middleware | Escopo de POC: manual é suficiente para demonstrar o padrão; retry automático fica como próximo passo documentado em [PRD.md §3.1](./PRD.md#31-fora-de-escopo) implícito — pode ser adicionado depois sem mudar o contrato. |

---

## 3. Modelo de domínio por serviço

### 3.1 Order Service

**Agregado `Order`**

| Campo | Tipo | Observação |
|---|---|---|
| `OrderId` | `Guid` | PK, gerado na criação |
| `CustomerId` | `Guid` | |
| `Items` | `List<OrderItem>` (Sku, Quantity, Price) | Value objects |
| `TotalAmount` | `decimal` | Calculado a partir de `Items` |
| `Status` | `OrderStatus` (enum) | `Created → Paid* → Reserved* → Shipped \| Cancelled` (*estados intermediários informativos, não obrigatórios na máquina de estados formal — ver §3.6) |
| `CreatedAt` / `UpdatedAt` | `DateTimeOffset` | |
| `CorrelationId` | `string` | Gerado na criação, propagado em todos os eventos da saga |

**Transições de estado válidas:** `Created → Cancelled` (via `PaymentRefunded` ou `ShipmentFailed`); `Created → Completed` (via `ShipmentScheduled`, se o Order Service optar por consumir também esse evento para fechar o ciclo — ver [arquitetura §11 item 6](./poc-saga-coreografada-kafka-dotnet.md#11-roteiro-sugerido-para-a-demonstração)).

### 3.2 Payment Service

**Agregado `Payment`**

| Campo | Tipo | Observação |
|---|---|---|
| `PaymentId` | `Guid` | PK |
| `OrderId` | `Guid` | Chave única lógica — 1 pagamento por pedido |
| `Amount` | `decimal` | |
| `Status` | `PaymentStatus` (enum) | `Pending → Approved \| Failed`; `Approved → Refunded` |
| `GatewayTransactionId` | `string?` | Retornado pelo gateway simulado |
| `CorrelationId` | `string` | |

Regra de idempotência de domínio (além da tabela `processed_events`): índice único em `OrderId` garante que duas tentativas de criar pagamento para o mesmo pedido não dupliquem a cobrança, mesmo em condições de corrida (ver [arquitetura §6, "Complementar"](./poc-saga-coreografada-kafka-dotnet.md#6-idempotência--traduzindo-o-padrão-do-artigo-para-net)).

### 3.3 Stock Service

**Agregado `StockReservation`**

| Campo | Tipo | Observação |
|---|---|---|
| `ReservationId` | `Guid` | PK |
| `OrderId` | `Guid` | Chave única lógica |
| `Items` | `List<ReservedItem>` (Sku, Quantity) | |
| `Status` | `ReservationStatus` (enum) | `Reserved \| Rejected` |
| `CorrelationId` | `string` | |

**Tabela `stock_levels`** (simplificada para a POC): `Sku`, `AvailableQuantity`. Seed inicial via migration/script para permitir forçar `StockRejected` na demo (SKU com quantidade zerada).

### 3.4 Shipping Service

**Agregado `Shipment`**

| Campo | Tipo | Observação |
|---|---|---|
| `ShipmentId` | `Guid` | PK |
| `OrderId` | `Guid` | Chave única lógica |
| `Status` | `ShipmentStatus` (enum) | `Scheduled \| Failed` |
| `EstimatedDeliveryDate` | `DateOnly?` | |
| `CorrelationId` | `string` | |

### 3.5 Saga Dashboard (opcional, read-only)

**Tabela de projeção `saga_status`**

| Campo | Tipo | Observação |
|---|---|---|
| `CorrelationId` | `string` | PK |
| `OrderId` | `Guid` | |
| `CurrentStep` | `string` | Último `eventType` recebido |
| `Status` | `string` | `InProgress \| Completed \| Compensating \| Cancelled` |
| `EventsTimeline` | `jsonb` | Lista ordenada de `{eventType, occurredAt, sourceService}` |
| `UpdatedAt` | `DateTimeOffset` | |

Consome **todos** os 9 tópicos de evento (não os DLQs). Não publica nada. Ver [arquitetura §9 item 3](./poc-saga-coreografada-kafka-dotnet.md#9-observabilidade--o-ponto-mais-delicado-segundo-o-artigo).

### 3.6 Máquina de estados da saga (visão global, para referência do dashboard)

```mermaid
stateDiagram-v2
    [*] --> OrderCreated
    OrderCreated --> PaymentApproved
    OrderCreated --> PaymentFailed
    PaymentApproved --> StockReserved
    PaymentApproved --> StockRejected
    StockReserved --> ShipmentScheduled
    StockReserved --> ShipmentFailed
    StockRejected --> PaymentRefunded
    PaymentRefunded --> OrderCancelled
    ShipmentFailed --> OrderCancelled: (via PaymentRefunded, se Payment Service também reagir a ShipmentFailed*)
    PaymentFailed --> OrderCancelled
    ShipmentScheduled --> [*]
    OrderCancelled --> [*]
```

\* Nota de design: no MVP, `ShipmentFailed` é consumido diretamente pelo Order Service (ver [arquitetura tabela §1](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc)). Se a POC quiser demonstrar uma cadeia de compensação de 2 saltos (estoque já reservado precisa ser liberado *e* pagamento estornado), isso é uma extensão de escopo — ver §9 "Extensões possíveis".

---

## 4. Contratos de evento — payloads específicos

O envelope genérico (`EventEnvelope<TPayload>`) está definido em [arquitetura §2](./poc-saga-coreografada-kafka-dotnet.md#2-contrato-de-evento). Os payloads específicos de cada evento estão formalizados em **[API-CONTRACTS.md](./API-CONTRACTS.md)** para não duplicar/divergir entre documentos.

---

## 5. Fluxo de processamento de um evento (detalhamento técnico)

Baseado em [arquitetura §7](./poc-saga-coreografada-kafka-dotnet.md#7-arquitetura-de-cada-serviço-clean-architecture--cqrs), detalhando o pipeline de behaviors do MediatR:

```mermaid
flowchart LR
    A[KafkaFlow Consumer] -->|deserializa envelope| B[MediatR.Send Command]
    B --> C{LoggingBehavior}
    C --> D{ValidationBehavior}
    D --> E{IdempotencyBehavior}
    E -->|eventId já processado| F[Curto-circuito: ack sem efeito]
    E -->|novo| G[Handler: efeito de negócio]
    G --> H[Grava agregado + processed_events + outbox_messages em 1 transação]
    H --> I[Commit do offset Kafka]
```

**Ordem dos behaviors importa:** Logging primeiro (loga toda tentativa, mesmo inválida) → Validation (rejeita payload malformado antes de tocar idempotência) → Idempotency (última barreira antes do handler de negócio).

**Regra de outbox publisher** (`IHostedService`, roda em background em cada serviço):
1. Poll periódico (ex: a cada 1–2s) na tabela `outbox_messages` filtrando `PublishedAt IS NULL`, ordenado por `CreatedAt`.
2. Publica no Kafka com `acks=all`.
3. Em caso de sucesso, marca `PublishedAt = now()`.
4. Em caso de falha, mantém a linha para retry no próximo poll (idempotente por natureza: reenviar o mesmo `eventId` não é um problema, pois os consumers também são idempotentes).

---

## 6. Resiliência e tratamento de erro

| Cenário | Comportamento esperado |
|---|---|
| Gateway de pagamento indisponível temporariamente | Retry com Polly (ex: 3 tentativas, backoff exponencial) dentro do handler, antes de decidir por `PaymentFailed`. |
| Erro de desserialização do envelope (schema inválido) | Mensagem vai direto para a DLQ do tópico correspondente, sem retry — não é um erro transiente. |
| Exceção não tratada no handler (bug) | KafkaFlow não comita o offset; mensagem é reprocessada no próximo poll. Após N tentativas (configurável), vai para DLQ para evitar poison message travando a partição. |
| Serviço cai entre gravar `processed_events`+`outbox` e comitar o offset | Ao subir de novo, o evento é reentregue; `IdempotencyBehavior` detecta `eventId` já processado e curto-circuita sem duplicar efeito — outbox publisher garante que o evento de saída já gravado eventualmente é publicado (idempotente, ver §5). |
| Mensagem poison (sempre falha) | Vai para `<topico>.dlq` após esgotar tentativas; retry é manual na POC (reprocessar a partir do Kafka UI ou script), conforme [arquitetura §3](./poc-saga-coreografada-kafka-dotnet.md#3-tópicos-kafka-um-por-tipo-de-evento). |

---

## 7. Observabilidade

Ver [arquitetura §9](./poc-saga-coreografada-kafka-dotnet.md#9-observabilidade--o-ponto-mais-delicado-segundo-o-artigo) para a motivação. Detalhamento técnico:

- **Logging**: Serilog com enricher customizado que injeta `CorrelationId` e `EventType` em todo log dentro do escopo de processamento de um evento (via `LogContext.PushProperty`).
- **Tracing**: `traceparent` (W3C Trace Context) propagado como Kafka message header. O `KafkaProducerService` injeta o header ativo do `Activity` atual antes de publicar; o consumer extrai o header e inicia o span filho com esse contexto pai, ligando os spans entre serviços diferentes na mesma árvore.
- **Métricas mínimas** (OpenTelemetry Metrics, opcional para POC): contagem de eventos processados/publicados por tipo, contagem de mensagens em DLQ, latência de processamento por handler.
- **Saga Dashboard**: ver §3.5.

---

## 8. Ambiente e infraestrutura

O `docker-compose.yml` completo (Kafka KRaft, Schema Registry, Kafka UI, 4 Postgres, criação de tópicos) já está definido em [arquitetura §10](./poc-saga-coreografada-kafka-dotnet.md#10-docker-composeyml--ambiente-kafka-para-a-poc) e deve ser usado como está, sem alterações de design — apenas extensão (ex: adicionar Jaeger/Zipkin se tracing visual for demonstrado, adicionar serviços .NET conforme forem implementados).

**Extensão sugerida ao compose ao implementar os serviços .NET:** adicionar um serviço por API/Worker (`order-service`, `payment-service`, `stock-service`, `shipping-service`, opcionalmente `saga-dashboard`), cada um com `depends_on: kafka (healthy)` + seu respectivo Postgres, seguindo o mesmo padrão de rede (`saga-net`) já estabelecido.

---

## 9. Extensões possíveis (fora do MVP, não implementar sem novo PRD)

- Cadeia de compensação de múltiplos saltos (liberar reserva de estoque quando o envio falha, antes de estornar pagamento).
- Retry automático com backoff exponencial via middleware do KafkaFlow, substituindo o retry manual da DLQ.
- Schema Registry com validação ativa (Avro/JSON Schema) — hoje citado em [arquitetura §4](./poc-saga-coreografada-kafka-dotnet.md#4-bibliotecas-net-recomendadas) como opcional.
- TLS/SASL no Kafka, segredos via Vault/Key Vault.
- Múltiplas réplicas de broker (`replication.factor=3`) para simular tolerância a falha de infraestrutura.

---

## 10. Documentos relacionados

- [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) — arquitetura de referência (diagramas, contrato de evento genérico, tópicos, docker-compose).
- [PRD.md](./PRD.md) — requisitos funcionais/não funcionais e critérios de aceite.
- [API-CONTRACTS.md](./API-CONTRACTS.md) — payloads de evento e endpoints REST formalizados.
- [TASKS.md](./TASKS.md) — backlog de implementação.
