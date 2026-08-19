# PRD — POC Saga Coreografada com Kafka em .NET

> Product Requirements Document. Documento irmão de [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) (arquitetura de referência) e [SDD.md](./SDD.md) (design técnico detalhado).

---

## 1. Contexto e motivação

O artigo ["Saga Coreografada na Prática"](https://eduplatform.com.br/articles/saga-coreografada-na-pratica-como-orquestrar-sem-orquestrador-usando-eventos) descreve, em Node.js, como implementar uma saga coreografada (sem orquestrador central) usando eventos. Esta POC existe para validar, em uma stack **.NET 8 + Kafka** — a stack usada no dia a dia do time —, se os mesmos padrões (contrato de evento, idempotência, outbox, compensação, observabilidade) se sustentam na prática, e para produzir um esqueleto de referência reaproveitável em projetos reais.

## 2. Problema a resolver

Hoje, ao desenhar uma jornada distribuída (ex: fluxos de pagamento/liquidação), a equipe tende a usar orquestração síncrona ou orquestradores centrais. Precisamos de um exemplo concreto e executável que demonstre:

- Como decompor uma jornada de negócio em eventos coreografados, sem acoplamento direto entre serviços.
- Como lidar com falhas parciais via **compensação** (cada serviço reage a eventos de falha e desfaz sua própria parte).
- Como garantir **idempotência** e **entrega confiável** (outbox pattern) em .NET com Kafka.
- Como manter **rastreabilidade** (`correlationId`, tracing distribuído) quando não há um orquestrador central que "sabe tudo".

## 3. Objetivo da POC

Demonstrar, com código funcional, a jornada de e-commerce **pedido → pagamento → estoque → envio** implementada como saga coreografada, incluindo o caminho feliz e pelo menos um caminho de compensação, rodando localmente via Docker Compose.

### 3.1 Fora de escopo

- Autenticação/autorização real entre serviços ou de usuário final.
- UI de cliente (frontend). Interação via API REST (Swagger/HTTP files) e Kafka UI.
- Alta disponibilidade / múltiplos brokers Kafka (réplicas). A POC roda com `replication.factor=1`.
- Deploy em ambiente cloud. Escopo é **local via Docker Compose**.
- Testes de carga/performance.
- Segurança de transporte (TLS/SASL no Kafka) — pode ser citado como próximo passo, não implementado.

## 4. Personas / público-alvo

| Persona | Necessidade |
|---|---|
| Desenvolvedor .NET do time | Entender, na prática, como implementar coreografia com Kafka usando as bibliotecas já adotadas (MediatR, EF Core, Polly). |
| Arquiteto / tech lead | Avaliar se o padrão é viável para uso em projetos reais (ex: fluxos financeiros) e quais trade-offs (observabilidade, complexidade operacional) ele traz. |
| Audiência de uma apresentação/demo interna | Acompanhar visualmente o fluxo de eventos e a compensação acontecendo, sem precisar ler código. |

## 5. Requisitos funcionais

| ID | Requisito | Referência na arquitetura |
|---|---|---|
| RF-01 | O sistema deve permitir criar um pedido via `POST /orders`, que publica `OrderCreated`. | [§1, §11 item 2](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc) |
| RF-02 | Ao consumir `OrderCreated`, o Payment Service deve aprovar ou reprovar o pagamento e publicar `PaymentApproved` ou `PaymentFailed`. | [§1](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc) |
| RF-03 | Ao consumir `PaymentApproved`, o Stock Service deve reservar estoque e publicar `StockReserved` ou `StockRejected`. | [§1](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc) |
| RF-04 | Ao consumir `StockReserved`, o Shipping Service deve agendar envio e publicar `ShipmentScheduled` ou `ShipmentFailed`. | [§1](./poc-saga-coreografada-kafka-dotnet.md#1-cenário-da-poc) |
| RF-05 | Ao consumir `StockRejected`, o Payment Service deve estornar o pagamento e publicar `PaymentRefunded`, sem depender de nenhum orquestrador. | [§1.2](./poc-saga-coreografada-kafka-dotnet.md#12-fluxo-de-compensação-estoque-indisponível) |
| RF-06 | Ao consumir `PaymentRefunded` ou `ShipmentFailed`, o Order Service deve marcar o pedido como `OrderCancelled`. | [§1.2](./poc-saga-coreografada-kafka-dotnet.md#12-fluxo-de-compensação-estoque-indisponível) |
| RF-07 | Todo evento deve seguir o envelope padrão (`eventId`, `eventType`, `version`, `occurredAt`, `payload`, `metadata.correlationId/sourceService`). | [§2](./poc-saga-coreografada-kafka-dotnet.md#2-contrato-de-evento) |
| RF-08 | Reprocessar o mesmo `eventId` não deve gerar efeito colateral duplicado (idempotência). | [§6](./poc-saga-coreografada-kafka-dotnet.md#6-idempotência--traduzindo-o-padrão-do-artigo-para-net) |
| RF-09 | A gravação do efeito de negócio e do evento de saída deve ser atômica (outbox pattern), evitando perda de evento por dual-write. | [§7](./poc-saga-coreografada-kafka-dotnet.md#7-arquitetura-de-cada-serviço-clean-architecture--cqrs) |
| RF-10 | Deve ser possível consultar o status de um pedido (ex: `GET /orders/{id}`) para acompanhar o andamento da saga. | Implícito no roteiro de demo, [§11](./poc-saga-coreografada-kafka-dotnet.md#11-roteiro-sugerido-para-a-demonstração) |
| RF-11 (opcional) | Um serviço observador (read-only) deve materializar o status agregado de cada saga por `correlationId`. | [§9 item 3](./poc-saga-coreografada-kafka-dotnet.md#9-observabilidade--o-ponto-mais-delicado-segundo-o-artigo) |

## 6. Requisitos não funcionais

| ID | Requisito |
|---|---|
| RNF-01 | Cada serviço deve ter seu próprio banco de dados (Database per Service). |
| RNF-02 | Nenhuma chamada síncrona (HTTP/gRPC) entre os 4 serviços de negócio durante a execução da saga — comunicação exclusivamente via Kafka. |
| RNF-03 | O ambiente completo deve subir via `docker-compose up` sem dependências manuais adicionais. |
| RNF-04 | Mensagens devem ser processadas com garantia at-least-once; duplicação deve ser absorvida por idempotência, não evitada por exactly-once. |
| RNF-05 | Todo evento publicado/consumido deve gerar log estruturado com `correlationId`. |
| RNF-06 | Falhas de processamento não devem travar o consumer indefinidamente — mensagens com erro recorrente devem ir para DLQ após N tentativas. |
| RNF-07 | Código organizado em Clean Architecture (Domain/Application/Infrastructure/Presentation) por serviço, consistente entre os 4 serviços. |
| RNF-08 | Tracing distribuído (OpenTelemetry) deve conectar spans de publish/consume entre serviços diferentes. |

## 7. Critérios de aceite da POC

1. **Demo 1 — fluxo feliz**: criar um pedido via API e observar, no Kafka UI e/ou no `GET /orders/{id}`, a progressão `OrderCreated → PaymentApproved → StockReserved → ShipmentScheduled` até o pedido ficar em estado final de sucesso.
2. **Demo 2 — compensação**: forçar indisponibilidade de estoque e observar `StockRejected → PaymentRefunded → OrderCancelled`, sem nenhuma chamada síncrona nova sendo feita — apenas reação a eventos.
3. **Demo 3 — idempotência** (opcional): reiniciar um serviço no meio do processamento e comprovar, via log/tabela `processed_events`, que a reentrega do broker não duplica o efeito colateral (ex: não cobra duas vezes).
4. **Demo 4 — observabilidade** (opcional): exibir a projeção de status por `correlationId` no serviço observador, e/ou uma trace distribuída ligando os 4 serviços no Jaeger/Zipkin.
5. Todos os 9 tópicos de evento + 4 DLQs definidos na arquitetura existem e estão sendo usados corretamente (chave de partição = `orderId`).

## 8. Métricas de sucesso da POC (qualitativas, por ser uma prova de conceito)

- Time consegue explicar o fluxo de compensação sem consultar um orquestrador central — comportamento emerge da composição dos 4 serviços.
- Estrutura de pastas e padrões (outbox, idempotência, behaviors do MediatR) são considerados reaproveitáveis para um projeto real pelo tech lead.
- Nenhum evento é perdido ou duplicado de forma visível durante as demos 1–3.

## 9. Riscos e mitigação

| Risco | Mitigação |
|---|---|
| Complexidade de debug sem orquestrador central | Demonstrado explicitamente via `correlationId` + Kafka UI + (opcional) dashboard de saga — ver [SDD.md §7](./SDD.md#7-observabilidade). |
| Ordem de mensagens fora da partição | Uso de `orderId` como chave de partição em todos os tópicos ([arquitetura §3](./poc-saga-coreografada-kafka-dotnet.md#3-tópicos-kafka-um-por-tipo-de-evento)). |
| Efeitos colaterais duplicados por reentrega at-least-once | Padrão de idempotência via tabela `processed_events` ([arquitetura §6](./poc-saga-coreografada-kafka-dotnet.md#6-idempotência--traduzindo-o-padrão-do-artigo-para-net)). |
| Escopo crescer além de POC (virar produto) | Este PRD fixa explicitamente o que está fora de escopo (§3.1); qualquer extensão exige novo PRD. |

## 10. Documentos relacionados

- [poc-saga-coreografada-kafka-dotnet.md](./poc-saga-coreografada-kafka-dotnet.md) — arquitetura de referência (fonte da verdade para diagramas, contrato de evento, docker-compose).
- [SDD.md](./SDD.md) — design técnico detalhado (módulos, contratos internos, decisões de implementação).
- [API-CONTRACTS.md](./API-CONTRACTS.md) — contratos formais dos eventos Kafka e endpoints REST.
- [TASKS.md](./TASKS.md) — backlog de implementação, quebrado por serviço e fase.
