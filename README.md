# 🚀 POC — Saga Coreografada com Kafka em .NET 8

[![.NET 8](https://img.shields.io/badge/.NET-8.0-blue)](https://dotnet.microsoft.com/)
[![Kafka](https://img.shields.io/badge/Kafka-Latest-green)](https://kafka.apache.org/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-blue)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)](https://www.docker.com/)
[![License](https://img.shields.io/badge/License-MIT-green)](#license)

Uma implementação de **saga coreografada** sem orquestrador central para uma jornada de e-commerce completa: **Pedido → Pagamento → Estoque → Envio**, usando Apache Kafka e .NET 8.

> 📚 **Novo no projeto?** Veja o **[Índice de Documentação](docs/INDICE.md)** para um mapa completo de todos os documentos.

---

## 📖 O Que É Isto?

Esta POC demonstra como implementar transações distribuídas em um sistema de microsserviços usando **sagas coreografadas** (cada serviço reage autonomamente a eventos, sem orquestrador central).

### Arquitetura
```
┌─────────┐      ┌──────────┐      ┌──────────┐      ┌──────────┐
│  Order  │─────▶│ Payment  │─────▶│  Stock   │─────▶│ Shipping │
│ Service │      │ Service  │      │ Service  │      │ Service  │
└─────────┘      └──────────┘      └──────────┘      └──────────┘
      ▲                                                    │
      └────────────────────────────────────────────────────┘
                    Via Kafka Events
                    (Saga completed)
```

### Características
- ✅ **4 serviços autônomos** (Order, Payment, Stock, Shipping)
- ✅ **Clean Architecture** (Domain, Application, Infrastructure, Api, Worker)
- ✅ **Database per Service** (cada serviço, seu PostgreSQL)
- ✅ **Outbox Pattern** (garante no-loss de eventos)
- ✅ **Idempotência** (processedEventsRepository previne duplicatas)
- ✅ **Observabilidade** (SagaDashboard, CorrelationId em todos os eventos)
- ✅ **Totalmente containerizado** (Docker Compose, sem localhost-only)

---

## 🛠️ Quick Start

### Pré-requisitos
- **Docker & Docker Compose** (v24+)
- **.NET 8 SDK** (apenas se rodar sem Docker)
- **Git**

### 1. Clone & Setup

```bash
# Clone
git clone https://github.com/seu-usuario/PocSagaCoreografada.git
cd PocSagaCoreografada

# Ou navegue se já estiver no projeto
cd D:\desenvolvimento\dotnet\PocSagaCoreografada
```

### 2. Iniciar Ambiente Completo

```bash
# Build e start tudo (Kafka, PostgreSQL, 5 APIs)
docker compose up --build

# ✅ Aguarde os logs aparecerem
# [order-api]     Now listening on http://0.0.0.0:5101
# [payment-api]   Now listening on http://0.0.0.0:5102
# [stock-api]     Now listening on http://0.0.0.0:5103
# [shipping-api]  Now listening on http://0.0.0.0:5104
# [sagadashboard] Now listening on http://0.0.0.0:5105
# [kafka-ui]      Now listening on http://0.0.0.0:8080
```

### 3. Criar um Pedido

```bash
# Criar pedido
curl -X POST http://localhost:5101/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "cust-001",
    "items": [
      {"sku": "SKU-001", "quantity": 2, "price": 50.00}
    ],
    "totalAmount": 100.00
  }'

# Resposta
# {
#   "orderId": "550e8400-e29b-41d4-a716-446655440000",
#   "status": "PENDING",
#   "correlationId": "saga-550e8400"
# }
```

### 4. Rastrear Saga

```bash
# Acessar SagaDashboard
# http://localhost:5105

# Ou via API
curl http://localhost:5105/sagas/saga-550e8400

# Resposta mostra timeline: Order Created → Payment Approved → Stock Reserved → Shipment Scheduled
```

### 5. Parar Ambiente

```bash
docker compose down      # Para containers
docker compose down -v   # Para E remove volumes (limpa bancos)
```

---

## 📁 Estrutura do Projeto

```
PocSagaCoreografada/
├── src/
│   ├── Order.Service/
│   │   ├── Order.Api/          # Minimal APIs
│   │   ├── Order.Worker/       # Kafka Consumers
│   │   ├── Order.Application/  # MediatR Handlers
│   │   ├── Order.Infrastructure/ # EF Core, Repositories
│   │   └── Order.Domain/       # Aggregates, Value Objects
│   │
│   ├── Payment.Service/        # Mesma estrutura acima
│   ├── Stock.Service/          # Mesma estrutura acima
│   ├── Shipping.Service/       # Mesma estrutura acima
│   │
│   └── SagaDashboard.Service/  # Read-only projection
│       ├── SagaDashboard.Api/
│       ├── SagaDashboard.Worker/
│       └── SagaDashboard.Infrastructure/
│
│   └── Shared/
│       ├── Shared.Contracts/     # EventEnvelope, Events, Topics constants
│       └── Shared.Infrastructure/ # Outbox, IdempotencyBehavior, KafkaFlow config
│
├── tests/
│   ├── Order.UnitTests/
│   ├── Order.IntegrationTests/
│   ├── Payment.UnitTests/
│   ├── Payment.IntegrationTests/
│   ├── Stock.UnitTests/
│   ├── Stock.IntegrationTests/
│   ├── Shipping.UnitTests/
│   └── Shipping.IntegrationTests/
│
├── docs/
│   ├── README.md                      # Este arquivo
│   ├── arquitetura.md                 # Diagramas C4 + decisões
│   ├── poc-saga-coreografada-kafka-dotnet.md  # Especificação técnica
│   ├── SDD.md                         # Design de domínio
│   ├── API-CONTRACTS.md               # Payloads + Endpoints
│   ├── TASKS.md                       # Backlog & status
│   ├── RUNBOOK-operacoes.md          # Como operar
│   ├── GUIA-troubleshooting.md       # Problemas & soluções
│   └── RUNBOOK-caminho-feliz.md      # Happy path detalhado
│
├── docker-compose.yml      # Kafka, PostgreSQL ×5, Kafka UI, Services
├── PocSagaCoreografada.slnx # Solution file
├── Directory.Packages.props # Versões centralizadas
├── Directory.Build.props    # Configuração global (.NET 8)
└── .gitignore
```

---

## 🎯 Fluxo Happy Path

1. **Cliente** → `POST /orders` (Order.Api)
2. **Order Service** publica `OrderCreated` → Kafka
3. **Payment Service** consome, aprova pagamento → publica `PaymentApproved`
4. **Stock Service** consome, reserva estoque → publica `StockReserved`
5. **Shipping Service** consome, agenda envio → publica `ShipmentScheduled`
6. **Order Service** consome, marca como enviado
7. **SagaDashboard** projeta status final ✅

**Latência esperada:** ~5-10s (end-to-end)

---

## 🔀 Fluxo de Compensação (Estoque Indisponível)

Se Stock Service rejeitar:

1. Stock publica `StockRejected`
2. Payment Service consome, refunda → publica `PaymentRefunded`
3. Order Service consome, cancela → publica `OrderCancelled`
4. SagaDashboard projeta status `CANCELLED` ❌

---

## 📚 Documentação

> 🗺️ **Procurando um documento específico?** Veja o **[Índice de Documentação Completo](docs/INDICE.md)** com mapa de navegação, fluxos de leitura recomendados, e matriz por público.

| Documento | Público | Conteúdo |
|-----------|---------|----------|
| **arquitetura.md** | Arquitetos, Sêniors | Diagramas C4, padrões, decisões |
| **poc-saga-coreografada-kafka-dotnet.md** | Todos | Especificação técnica, tópicos, contrato |
| **SDD.md** | Devs, Arquitetos | Design de domínio, ADRs, pipeline |
| **API-CONTRACTS.md** | Devs, QA | Payloads de evento + endpoints REST |
| **TASKS.md** | Gerentes, Devs | Backlog, fases, status de implementação |
| **RUNBOOK-operacoes.md** | DevOps, SRE | Startup, health checks, escalabilidade |
| **GUIA-troubleshooting.md** | Devs, DevOps | Problemas comuns & soluções |
| **RUNBOOK-caminho-feliz.md** | QA, Devs | Como testar happy path |

---

## 🔧 Comandos Úteis

### Build & Test

```bash
# Build tudo
dotnet build PocSagaCoreografada.slnx

# Testes unitários (sem Docker)
dotnet test tests/Order.UnitTests/Order.UnitTests.csproj
dotnet test tests/Payment.UnitTests/Payment.UnitTests.csproj

# Testes integração (com Docker)
dotnet test tests/Order.IntegrationTests/Order.IntegrationTests.csproj

# Um test específico
dotnet test tests/Order.UnitTests/Order.UnitTests.csproj \
  --filter "FullyQualifiedName~CreateOrderCommandHandlerTests"
```

### Database

```bash
# Criar migração
dotnet ef migrations add <MigrationName> \
  --project src/Order.Service/Order.Infrastructure/ \
  --startup-project src/Order.Service/Order.Api/ \
  --context OrderDbContext

# Aplicar migrações
dotnet ef database update \
  --project src/Order.Service/Order.Infrastructure/ \
  --startup-project src/Order.Service/Order.Api/
```

### Kafka & PostgreSQL

```bash
# Ver tópicos
docker exec kafka /opt/kafka/bin/kafka-topics.sh \
  --bootstrap-server localhost:9092 \
  --list

# Consumir eventos (debugging)
docker exec kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --from-beginning

# Conectar ao banco
docker exec -it postgres-order psql -U postgres -d order_db

# Ver dados
docker exec postgres-order psql -U postgres -d order_db -c "SELECT * FROM orders;"
```

### Logs & Monitoring

```bash
# Todos os logs
docker compose logs -f

# Um serviço
docker compose logs -f order-api

# Buscar por padrão
docker compose logs | grep "error\|exception\|saga-id"

# Acessar dashboards
# Kafka UI:    http://localhost:8080
# SagaDashboard: http://localhost:5105
```

---

## 🏗️ Padrões Arquiteturais

### Clean Architecture (por serviço)
```
Domain
  ↑ (no frameworks)
Application (MediatR)
  ↑ (business logic)
Infrastructure (EF Core)
  ↑ (data access)
Api / Worker (entry points)
```

### Saga Coreografada
- Sem orquestrador central
- Cada serviço reage a eventos autonomamente
- Compensação descentralizada

### Database per Service
- Cada serviço, seu PostgreSQL próprio
- Autonomia; polyglot persistence

### Outbox Pattern
- Atomicidade local: INSERT entity + INSERT outbox_message na mesma TX
- Background service drena eventos para Kafka
- No-loss guarantee

### Idempotência
- ProcessedEventsRepository registra eventId já processado
- Previne duplicatas em caso de retry

### Event Envelope
```json
{
  "eventId": "<uuid>",
  "eventType": "OrderCreated",
  "version": 1,
  "occurredAt": "2026-08-23T...",
  "payload": { "orderId", "customerId", ... },
  "metadata": { "correlationId", "sourceService" }
}
```

---

## 🚀 Deploy (Exemplos)

### Docker Compose (Local/Dev)
```bash
docker compose up -d
```

### Kubernetes (Produção)
```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/deployment-order-api.yaml
# ... mais deployments
```

Ver `docs/RUNBOOK-operacoes.md` para detalhes.

---

## 🧪 Testes

### Estrutura
- **Unit Tests:** lógica de domínio (sem DB)
- **Integration Tests:** com Testcontainers (PostgreSQL real)

### Rodar Todos
```bash
# Unit tests (rápido, ~30s)
for service in Order Payment Stock Shipping; do
  dotnet test tests/${service}.UnitTests/${service}.UnitTests.csproj
done

# Integration tests (mais lento, ~2-3 min, requer Docker)
for service in Order Payment Stock Shipping; do
  dotnet test tests/${service}.IntegrationTests/${service}.IntegrationTests.csproj
done
```

---

## 🔍 Observabilidade

### CorrelationId
Cada saga recebe um `correlationId` único (`saga-<orderId>`). Aparece em:
- Todos os eventos Kafka
- Todos os logs (Serilog estruturado)
- SagaDashboard (para rastreamento)

### SagaDashboard
Acesse http://localhost:5105 para ver:
- Timeline de eventos de uma saga
- Status atual (PENDING, APPROVED, RESERVED, SHIPPED, CANCELLED)
- Timestamps e metadados

### Logs Estruturados
```json
{
  "CorrelationId": "saga-550e8400",
  "EventId": "event-uuid",
  "Service": "Order.Api",
  "Message": "Order created successfully",
  "OrderId": "order-123"
}
```

---

## 📊 Stack Técnico

| Layer | Tecnologia |
|-------|-----------|
| **Framework** | .NET 8, C# 13 |
| **HTTP** | ASP.NET Core Minimal APIs |
| **CQRS** | MediatR |
| **Eventos** | Apache Kafka + KafkaFlow |
| **Banco** | PostgreSQL + EF Core (Npgsql) |
| **Logs** | Serilog |
| **Container** | Docker & Docker Compose |
| **Testes** | xUnit, FluentAssertions, Testcontainers |

---

## ⚠️ Limitações & Trade-offs

| Aspecto | Realidade |
|--------|-----------|
| **Consistência** | Eventual (5-10s convergência) |
| **Transações ACID** | Não; atomicidade é local por serviço |
| **Rastreamento** | Requer correlationId em todos os eventos |
| **Debugging** | Mais complexo (cross-service) |
| **SagaFlow Visibility** | Resolvido com SagaDashboard |

---

## 🐛 Problemas Comuns

| Problema | Solução |
|----------|---------|
| Porta já em uso | `docker compose down; docker compose up` |
| "Docker daemon not running" | Abrir Docker Desktop |
| Kafka não conecta | `docker compose restart kafka; sleep 15` |
| Tabelas não existem | Migrations automáticas; reiniciar API |
| Saga travada | Ver SagaDashboard; checar logs; reiniciar worker |
| Sagas lentas | Aumentar partições Kafka; escalar workers |

Ver **docs/GUIA-troubleshooting.md** para diagnóstico detalhado.

---

## 🤝 Contribuindo

1. Fork o repositório
2. Crie branch feature (`git checkout -b feature/melhoria`)
3. Commit mudanças (`git commit -m "feat: descrição"`)
4. Push (`git push origin feature/melhoria`)
5. Abra Pull Request

**Padrões:**
- Clean Code + DDD + TDD
- Migrations EF Core versionadas
- Testes para comportamento novo
- Logs estruturados com CorrelationId

---

## 📖 Referências

- [Saga Pattern](https://microservices.io/patterns/data/saga.html)
- [Artigo Original (Node.js)](https://eduplatform.com.br/articles/saga-coreografada-na-pratica)
- [Apache Kafka Docs](https://kafka.apache.org/documentation/)
- [EF Core + PostgreSQL](https://learn.microsoft.com/en-us/ef/core/providers/postgresql/)
- [MediatR](https://github.com/jbogard/MediatR)

---

## 📄 License

MIT License — veja [LICENSE](LICENSE) para detalhes.

---

## 👥 Autor

**Uirá Peixoto**  
Email: uira.peixoto@gmail.com  
GitHub: [@seu-usuario](https://github.com/seu-usuario)

---

## 📞 Suporte

- **Issues:** [GitHub Issues](https://github.com/seu-usuario/PocSagaCoreografada/issues)
- **Slack:** #saga-coreografada (internal)
- **On-Call:** Slack #oncall

---

## 🗺️ Roadmap

- [ ] Circuit Breaker (Polly) para Payment Gateway
- [ ] Dead Letter Queue (DLQ) com retry exponencial
- [ ] Schema Registry (Avro/JSON Schema)
- [ ] OpenTelemetry + Jaeger (distributed tracing)
- [ ] Prometheus + Grafana (metrics)
- [ ] Kubernetes deployment (HPA)
- [ ] Testes E2E (Playwright)

---

**Última atualização:** 2026-08-23  
**Status:** ✅ Production-Ready POC
