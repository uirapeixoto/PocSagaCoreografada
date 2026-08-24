# Runbook de Operações — POC Saga Coreografada

**Versão:** 1.0  
**Última atualização:** 2026-08-23  
**Público:** DevOps, SRE, Operações

---

## 📋 Índice

1. [Startup & Shutdown](#startup--shutdown)
2. [Verificações de Saúde](#verificações-de-saúde)
3. [Procedimentos Operacionais Comuns](#procedimentos-operacionais-comuns)
4. [Escala Horizontal](#escala-horizontal)
5. [Backup & Disaster Recovery](#backup--disaster-recovery)
6. [Monitoramento em Tempo Real](#monitoramento-em-tempo-real)
7. [Incidentes Críticos](#incidentes-críticos)
8. [Checklist de Pré-Deploy](#checklist-de-pré-deploy)

---

## 🚀 Startup & Shutdown

### **Iniciar Ambiente Local Completo**

```bash
# 1. Navegar para o diretório do projeto
cd D:\desenvolvimento\dotnet\PocSagaCoreografada

# 2. Build e start dos containers (Kafka, PostgreSQL, Services)
docker compose up --build

# ✅ Aguardar logs:
# "Starting Order.Api on http://localhost:5101"
# "Starting Kafka on port 9092"
# etc.

# ⏱️ Tempo esperado: 30-60s (primeira execução)
```

### **Parar Ambiente Limpo**

```bash
# Parar containers sem remover volumes
docker compose down

# Parar E remover volumes (limpa banco de dados)
docker compose down -v

# Apenas parar (sem desligar)
docker compose pause
```

### **Reiniciar um Serviço Específico**

```bash
# Exemplo: reiniciar Order.Api
docker compose restart order-api

# Ou rebuild + restart
docker compose up -d --build order-api
```

---

## 🏥 Verificações de Saúde

### **Health Check Rápido (Todos os Serviços)**

```bash
# Script de health check (bash)
#!/bin/bash

echo "=== Order Service ==="
curl -s http://localhost:5101/health || echo "❌ Order API down"

echo "=== Payment Service ==="
curl -s http://localhost:5102/health || echo "❌ Payment API down"

echo "=== Stock Service ==="
curl -s http://localhost:5103/health || echo "❌ Stock API down"

echo "=== Shipping Service ==="
curl -s http://localhost:5104/health || echo "❌ Shipping API down"

echo "=== SagaDashboard ==="
curl -s http://localhost:5105/health || echo "❌ SagaDashboard API down"

echo "=== Kafka UI ==="
curl -s http://localhost:8080 || echo "❌ Kafka UI down"
```

### **Verificar Status do Kafka**

```bash
# Acessar Kafka UI
# http://localhost:8080

# Ou via CLI dentro do container
docker exec -it kafka /opt/kafka/bin/kafka-broker-api-versions.sh --bootstrap-server localhost:9092

# Listar tópicos
docker exec -it kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server localhost:9092 --list

# Verificar mensagens em um tópico
docker exec -it kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --from-beginning \
  --max-messages 5
```

### **Verificar Status do PostgreSQL**

```bash
# Conectar ao banco Order
docker exec -it postgres-order psql -U postgres -d order_db -c "SELECT COUNT(*) FROM orders;"

# Listar todos os bancos
docker exec -it postgres-order psql -U postgres -c "\l"

# Verificar tabelas do Order
docker exec -it postgres-order psql -U postgres -d order_db -c "\dt"
```

### **Logs em Tempo Real**

```bash
# Todos os serviços
docker compose logs -f

# Apenas um serviço
docker compose logs -f order-api
docker compose logs -f payment-worker

# Últimas 100 linhas
docker compose logs --tail=100 payment-api
```

---

## ⚙️ Procedimentos Operacionais Comuns

### **1. Criar uma Migração EF Core Novo**

**Contexto:** Você alterou a entidade `Order` e precisa criar migração.

```bash
# Abra um terminal dentro do projeto

# Exemplo: Order Service
dotnet ef migrations add AddOrderStatusColumn \
  --project src/Order.Service/Order.Infrastructure/Order.Infrastructure.csproj \
  --startup-project src/Order.Service/Order.Api/Order.Api.csproj \
  --context OrderDbContext \
  --output-dir Persistence/Migrations

# Verificar migração criada
ls src/Order.Service/Order.Infrastructure/Persistence/Migrations/

# Na próxima execução do docker compose up, a migração rodará automaticamente
# via DbContext.Database.MigrateAsync() no startup
```

### **2. Resetar um Banco de Dados**

**Contexto:** Precisa limpar dados de teste, volta ao schema vazio.

```bash
# Opção 1: Remover volume Docker (mais rápido)
docker compose down -v
docker compose up -d

# Opção 2: Via SQL direto
docker exec -it postgres-order psql -U postgres -d order_db -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"
```

### **3. Ler Eventos Publicados (Kafka)**

**Contexto:** Debugar: qual evento foi publicado depois que criei um pedido?

```bash
# Terminal 1: Escuta order.created
docker exec -it kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --from-beginning

# Terminal 2: Cria um pedido
curl -X POST http://localhost:5101/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "cust-001",
    "items": [{"sku": "SKU-001", "quantity": 2, "price": 50}],
    "totalAmount": 100
  }'

# Terminal 1 deve exibir o evento JSON
```

### **4. Limpar Outbox Travado**

**Contexto:** OutboxPublisherService não está drenando mensagens (possível bug).

```bash
# Ver dados no outbox
docker exec -it postgres-order psql -U postgres -d order_db -c "SELECT id, event_type, created_at FROM outbox_messages LIMIT 10;"

# Forçar delete (⚠️ use apenas se tiver certeza que foi publicado)
docker exec -it postgres-order psql -U postgres -d order_db -c "DELETE FROM outbox_messages WHERE id = '<id>';"

# Ou resetar tudo
docker exec -it postgres-order psql -U postgres -d order_db -c "DELETE FROM outbox_messages;"
```

### **5. Reprocessar Evento (Replay)**

**Contexto:** Um evento falhou e você quer reaplicar.

```bash
# Remover o evento de processed_events (permite re-processar)
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM processed_events WHERE event_id = '<guid-do-evento>';"

# Republish do Kafka (se tiver DLQ consumer)
# Ou manualmente consumir do tópico novamente
```

### **6. Scale Horizontal (Docker Compose)**

**Contexto:** Quer mais replicas de um serviço para teste de carga.

```bash
# Escalar Payment.Worker para 3 instâncias
docker compose up -d --scale payment-worker=3

# Verificar
docker compose ps | grep payment-worker
```

---

## 📈 Escala Horizontal

### **Em Kubernetes (Recomendado para Produção)**

```yaml
# deployment-payment-worker.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: payment-worker
spec:
  replicas: 3  # Começa com 3
  selector:
    matchLabels:
      app: payment-worker
  template:
    metadata:
      labels:
        app: payment-worker
    spec:
      containers:
      - name: payment-worker
        image: myregistry.azurecr.io/payment-worker:latest
        resources:
          requests:
            cpu: 250m
            memory: 512Mi
          limits:
            cpu: 500m
            memory: 1Gi
      - name: prometheus-exporter  # Para metricas
        image: myregistry.azurecr.io/prometheus-exporter:latest
---
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: payment-worker-hpa
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: payment-worker
  minReplicas: 3
  maxReplicas: 10
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 70  # Scale up quando CPU > 70%
  - type: Resource
    resource:
      name: memory
      target:
        type: Utilization
        averageUtilization: 80
```

### **Considerações de Escala**

| Serviço | Escala? | Rationale |
|---------|---------|-----------|
| **Order.Api** | ✅ Sim | Stateless; pode ter N replicas atrás de load balancer |
| **Order.Worker** | ⚠️ Cuidado | Consumer groups no Kafka; máx 3 replicas (3 partições/tópico). Mais replicas = idleness |
| **Payment.Worker** | ⚠️ Cuidado | Mesmo como acima |
| **Stock.Worker** | ⚠️ Cuidado | Idem |
| **Shipping.Worker** | ⚠️ Cuidado | Idem |
| **SagaDashboard.Worker** | ⚠️ Cuidado | Single consumer (não há particionamento de projeção) |
| **Kafka** | ✅ Sim | Cluster mode (réplicas do broker) |
| **PostgreSQL** | ⚠️ Replicação | Read replicas para queries pesadas; escrita ainda é master |

**Nota:** Workers estão vinculados a consumer groups do Kafka. Replicar além do número de partições causa idleness. Para Payment.Worker com 3 partições:
- 1 worker: processa 3 partições
- 2 workers: 1 cada (com 1 idle)
- 3 workers: 1 cada (perfeito)
- 4+ workers: alguns ficam sempre idle

---

## 💾 Backup & Disaster Recovery

### **Backup Automático (PostgreSQL)**

```bash
# Backup de um banco
docker exec postgres-order pg_dump -U postgres -d order_db > order_db_backup.sql

# Backup de todos os bancos
for db in order_db payment_db stock_db shipping_db sagadashboard_db; do
  docker exec postgres-order pg_dump -U postgres -d $db > ${db}_$(date +%Y%m%d_%H%M%S).sql
done

# Armazenar em S3 (exemplo com AWS CLI)
aws s3 cp order_db_backup.sql s3://my-bucket/backups/$(date +%Y%m%d).sql
```

### **Restore de Banco**

```bash
# Restaurar
docker exec -i postgres-order psql -U postgres -d order_db < order_db_backup.sql
```

### **Replay de Eventos (Kafka)**

Se um banco foi corrompido mas o Kafka ainda tem eventos históricos:

```bash
# 1. Resetar banco
docker exec postgres-order psql -U postgres -d order_db -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"

# 2. Deletar processed_events (permite re-processar)
docker exec postgres-order psql -U postgres -d order_db -c "TRUNCATE processed_events;"

# 3. Reiniciar serviços (lêem Kafka from beginning)
docker compose restart order-worker payment-worker stock-worker shipping-worker

# 4. Monitorar sagas sendo reaplicadas
docker compose logs -f sagadashboard-worker
```

### **Política de Retenção Kafka**

```bash
# Ver config atual
docker exec kafka /opt/kafka/bin/kafka-configs.sh \
  --bootstrap-server localhost:9092 \
  --entity-type topics \
  --entity-name order.created \
  --describe

# Aumentar retenção para 30 dias
docker exec kafka /opt/kafka/bin/kafka-configs.sh \
  --bootstrap-server localhost:9092 \
  --entity-type topics \
  --entity-name order.created \
  --alter \
  --add-config retention.ms=2592000000

# Verificar
docker exec kafka /opt/kafka/bin/kafka-configs.sh \
  --bootstrap-server localhost:9092 \
  --entity-type topics \
  --entity-name order.created \
  --describe
```

---

## 📊 Monitoramento em Tempo Real

### **Prometheus + Grafana (Docker)**

```yaml
# docker-compose.yml (adicionar)
services:
  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9090:9090"
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml
    command:
      - '--config.file=/etc/prometheus/prometheus.yml'

  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
```

```yaml
# prometheus.yml
global:
  scrape_interval: 15s

scrape_configs:
  - job_name: 'order-api'
    static_configs:
      - targets: ['localhost:5101']
    metrics_path: '/metrics'

  - job_name: 'kafka'
    static_configs:
      - targets: ['localhost:9090']  # JMX Exporter do Kafka
```

### **Métricas Críticas para Monitorar**

| Métrica | Descrição | Alerta |
|---------|-----------|--------|
| `saga_latency_ms` | Tempo pedido → envio | > 30s |
| `outbox_pending_messages` | Mensagens não drenadas | > 100 |
| `kafka_consumer_lag` | Atraso do consumer | > 1000 mensagens |
| `payment_gateway_errors_total` | Erros ao chamar gateway | > 5/min |
| `postgres_connections` | Conexões ativas | > 80% do pool |
| `saga_failures_total` | Sagas falhadas | > 1% da taxa |

### **Logs Estruturados (Serilog)**

```json
// Exemplo de log estruturado
{
  "Timestamp": "2026-08-23T14:32:00.000Z",
  "Level": "Information",
  "MessageTemplate": "Order created: {OrderId}",
  "Properties": {
    "OrderId": "order-123",
    "CorrelationId": "saga-77f0",
    "CustomerId": "cust-001",
    "Amount": 150.00,
    "Service": "Order.Api"
  }
}
```

**Para buscar logs de uma saga específica:**
```bash
# Via ELK Stack (Elasticsearch)
GET /logs-*/_search
{
  "query": {
    "match": {
      "Properties.CorrelationId": "saga-77f0"
    }
  }
}
```

---

## 🚨 Incidentes Críticos

### **Incidente: Kafka indisponível**

**Sintomas:** Todos os workers travam; APIs respondendo mas sagas não avançam.

```bash
# 1. Verificar se Kafka está up
curl -s http://localhost:8080 && echo "Kafka UI OK" || echo "❌ Kafka DOWN"

# 2. Reiniciar broker
docker compose restart kafka

# 3. Aguardar 30s e verificar consumer connections
docker exec kafka /opt/kafka/bin/kafka-consumer-groups.sh \
  --bootstrap-server localhost:9092 \
  --list

# 4. Se problema persistir, resetar Kafka
docker compose down -v kafka
docker compose up -d kafka
# ⚠️ AVISO: perde todas as mensagens não consumidas
```

### **Incidente: PostgreSQL Cheio**

**Sintomas:** Inserts falhando com "disk full"; outbox travado.

```bash
# 1. Verificar uso de disco
docker exec postgres-order df -h /var/lib/postgresql/data

# 2. Limpar old WAL files (Write-Ahead Logs)
docker exec postgres-order pg_archivecleanup -d /var/lib/postgresql/data 0000000100000000000000FF

# 3. Vacuum agressivo (pode ser lento)
docker exec postgres-order psql -U postgres -d order_db -c "VACUUM FULL;"

# 4. Se ainda cheio, aumentar volume Docker
docker volume inspect postgres-order_data
# Aumentar size em docker-compose.yml e recrear
```

### **Incidente: Evento Duplicado Processado**

**Sintomas:** Pedido aparece 2x no banco; saga com divergências.

```bash
# 1. Verificar evento no processed_events
docker exec postgres-order psql -U postgres -d order_db -c \
  "SELECT event_id, processed_at FROM processed_events WHERE event_id = '<uuid>';"

# 2. Se não existe, adicionar manualmente (previne reprocessamento)
docker exec postgres-order psql -U postgres -d order_db -c \
  "INSERT INTO processed_events (event_id, processed_at) VALUES ('<uuid>', NOW());"

# 3. Se pedido duplicado foi criado, deletar (com cuidado)
docker exec postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM orders WHERE id = '<order-id>' AND created_at > NOW() - INTERVAL '5 minutes';"

# 4. Monitorar logs por duplicatas
docker compose logs --grep "eventId.*processed"
```

### **Incidente: Saga Travada (Esperando Evento)**

**Sintomas:** Pedido em PENDING; nenhum evento de payment após 5 minutos.

```bash
# 1. Verificar se pedido existe
docker exec postgres-order psql -U postgres -d order_db -c \
  "SELECT id, status, created_at FROM orders WHERE id = 'order-123';"

# 2. Verificar se OrderCreated foi publicado
docker exec kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --from-beginning | grep "order-123"

# 3. Se não, outbox travado → limpar
docker exec postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM outbox_messages WHERE event_type = 'OrderCreated' AND created_at < NOW() - INTERVAL '10 minutes';"

# 4. Monitorar Payment.Worker logs
docker compose logs -f payment-worker | grep "order-123"
```

---

## ✅ Checklist de Pré-Deploy

### **Antes de Colocar em Produção**

- [ ] **Build**: `dotnet build PocSagaCoreografada.slnx` passa sem warnings
- [ ] **Testes Unitários**: `dotnet test tests/Order.UnitTests` etc. (todos passar)
- [ ] **Testes Integração**: `dotnet test tests/Order.IntegrationTests` (com Docker rodando)
- [ ] **Docker Build**: `docker compose build` sucesso
- [ ] **Migrations**: Todas as migrações EF Core criadas e testadas
- [ ] **Logs**: Serilog configurado com correlation ID em todos os handlers
- [ ] **Kafka Topics**: Tópicos criados com 3 partições, retenção = 7 dias
- [ ] **PostgreSQL**: Backups automáticos configurados; retenção de logs = 30 dias
- [ ] **Health Checks**: Todos os endpoints `/health` respondendo
- [ ] **Observabilidade**: CorrelationId propagado; SagaDashboard projetando
- [ ] **Segurança**: Senhas de DB em secrets (não em código); HTTPS habilitado
- [ ] **Capacity Planning**: CPU/Mem reservados; HPA configurado (K8s)
- [ ] **Runbook**: Documento atualizado; on-call sabe ler logs
- [ ] **Incidentes**: Cenários críticos testados (Kafka down, DB cheio, etc.)

### **Rollback Plan**

Se deploy falhar:

```bash
# 1. Revert código
git revert <commit-id>
git push origin main

# 2. Rebuild e redeploy versão anterior
docker compose down
git checkout main~1
docker compose up -d --build

# 3. Se DB migration foi para frente, aplicar down (se tiver)
dotnet ef migrations list
# Rolar back manualmente via SQL se necessário

# 4. Notificar stakeholders
# "Rollback para version X.Y.Z"
```

---

## 📞 Contatos e Escalação

| Papel | Responsável | Contato |
|------|---|---|
| **On-Call DevOps** | — | Slack: #oncall |
| **Platform Lead** | — | uira.peixoto@gmail.com |
| **Kafka Admin** | — | Confluence: Kafka Runbook |

---

**Versão Final:** 1.0  
**Próxima Review:** 2026-09-23
