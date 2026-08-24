# Guia de Troubleshooting — POC Saga Coreografada

**Versão:** 1.0  
**Data:** 2026-08-23  
**Público:** Desenvolvedores, DevOps, SRE

---

## 📋 Índice

1. [Problemas de Startup](#problemas-de-startup)
2. [Problemas de Conectividade](#problemas-de-conectividade)
3. [Problemas de Dados (Postgres)](#problemas-de-dados-postgres)
4. [Problemas de Sagas (Fluxo)](#problemas-de-sagas-fluxo)
5. [Problemas de Performance](#problemas-de-performance)
6. [Problemas de Logs & Observabilidade](#problemas-de-logs--observabilidade)
7. [Problemas de Testes](#problemas-de-testes)
8. [Matriz de Diagnóstico Rápido](#matriz-de-diagnóstico-rápido)

---

## 🚀 Problemas de Startup

### **❌ "Address already in use" (porta 5101, 5102, etc.)**

**Causa:** Containers anteriores ainda rodando; ou outro processo na porta.

**Diagnóstico:**
```bash
# Ver containers rodando
docker ps

# Ver portas em uso
netstat -ano | findstr :5101   # Windows
lsof -i :5101                   # macOS/Linux

# Ver qual processo está usando
tasklist | findstr <PID>        # Windows
ps aux | grep <PID>             # macOS/Linux
```

**Solução:**
```bash
# Opção 1: Parar containers
docker compose down

# Opção 2: Matar processo manualmente
taskkill /PID <PID> /F          # Windows
kill -9 <PID>                   # macOS/Linux

# Opção 3: Usar porta diferente
# Editar docker-compose.yml: ports: ["5201:5101"]
```

---

### **❌ "Docker daemon not running"**

**Causa:** Docker Desktop não iniciado.

**Diagnóstico:**
```bash
docker ps  # Deve listar containers (mesmo que vazio)
```

**Solução:**
```bash
# macOS/Windows
# Abra Docker Desktop da lista de aplicativos

# Linux (systemd)
sudo systemctl start docker

# Verificar
docker ps
```

---

### **❌ "Cannot connect to Kafka" (timeout após 60s)**

**Causa:** Kafka container não subiu; ou problema de networking Docker.

**Diagnóstico:**
```bash
# Ver logs do Kafka
docker compose logs kafka | tail -50

# Testar conectividade ao Kafka
docker exec kafka /opt/kafka/bin/kafka-broker-api-versions.sh \
  --bootstrap-server localhost:9092

# Ver se container existe
docker ps | grep kafka
```

**Solução:**
```bash
# Opção 1: Reiniciar Kafka
docker compose restart kafka
sleep 15  # Aguardar start

# Opção 2: Reconstruir
docker compose down kafka
docker compose up -d kafka

# Opção 3: Reset completo (⚠️ perde dados)
docker compose down -v kafka
docker compose up -d kafka

# Verificar novo
docker exec kafka /opt/kafka/bin/kafka-topics.sh \
  --bootstrap-server localhost:9092 \
  --list
```

---

### **❌ "EF Core migration pending"**

**Causa:** Banco tem schema antigo; migração não foi aplicada.

**Diagnóstico:**
```bash
# Conectar ao banco Order
docker exec -it postgres-order psql -U postgres -d order_db -c "\dt"

# Ver migrações aplicadas
# (EF Core salva em __EFMigrationsHistory)
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "SELECT migration_id FROM __EFMigrationsHistory ORDER BY migration_id DESC LIMIT 5;"
```

**Solução:**
```bash
# Opção 1: API faz auto-migration no startup
# Simplesmente reinicie o serviço
docker compose restart order-api

# Opção 2: Manual (via CLI)
dotnet ef database update \
  --project src/Order.Service/Order.Infrastructure/ \
  --startup-project src/Order.Service/Order.Api/

# Opção 3: Reset (⚠️ limpa dados)
docker exec postgres-order psql -U postgres -d order_db -c \
  "DROP TABLE __EFMigrationsHistory; DROP SCHEMA public CASCADE; CREATE SCHEMA public;"
docker compose restart order-api
```

---

## 🔌 Problemas de Conectividade

### **❌ "Failed to connect to Kafka broker" (workers não conectam)**

**Sintomas:**
```
error: Failed to connect to bootstrap.servers (broker unavailable)
```

**Diagnóstico:**
```bash
# 1. Verificar se Kafka está rodando
docker ps | grep kafka

# 2. Verificar IP/hostname
docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' kafka

# 3. Testar conectividade do container do worker
docker exec order-worker nc -zv kafka 9092

# 4. Ver logs do worker
docker compose logs order-worker | grep -i "connection\|error"
```

**Solução:**
```bash
# Opção 1: Verificar docker-compose.yml
# Os serviços usam "kafka" como hostname (interno), não "localhost"
# Não mudar para 127.0.0.1 ou localhost!

# Opção 2: Reiniciar tudo
docker compose down
docker compose up -d

# Opção 3: Verificar network
docker network ls | grep postgres  # Procure por <project>_default
docker network inspect <project>_default
```

---

### **❌ "Timeout connecting to PostgreSQL"**

**Sintomas:**
```
Timeout expiring: timeout expired. The timeout period elapsed prior to completion of operation or the server is not responding.
```

**Diagnóstico:**
```bash
# 1. Verificar se Postgres está rodando
docker ps | grep postgres

# 2. Testar conexão
docker exec -it postgres-order psql -U postgres -d postgres -c "SELECT 1;" || echo "❌ DOWN"

# 3. Ver logs
docker compose logs postgres-order | tail -30

# 4. Verificar porta
docker port postgres-order | grep 5432
```

**Solução:**
```bash
# Opção 1: Reiniciar Postgres
docker compose restart postgres-order

# Opção 2: Reset (⚠️ perde dados)
docker compose down -v postgres-order
docker compose up -d postgres-order
sleep 10

# Opção 3: Limpar conexões stale
docker exec postgres-order psql -U postgres -d postgres -c \
  "SELECT pg_terminate_backend(pg_stat_activity.pid) 
   FROM pg_stat_activity 
   WHERE pg_stat_activity.datname = 'order_db' 
   AND pid <> pg_backend_pid();"
```

---

## 🗄️ Problemas de Dados (Postgres)

### **❌ "Relation does not exist" (table not found)**

**Sintomas:**
```
ERROR: relation "orders" does not exist
```

**Causa:** Migração não foi aplicada; ou banco errado.

**Diagnóstico:**
```bash
# Ver tabelas
docker exec -it postgres-order psql -U postgres -d order_db -c "\dt"

# Ver banco correto
docker exec -it postgres-order psql -U postgres -l
```

**Solução:**
```bash
# Opção 1: Aplicar migração
docker compose restart order-api  # Auto-migration no startup

# Opção 2: Manual
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "CREATE TABLE orders (id UUID PRIMARY KEY, status VARCHAR(50), created_at TIMESTAMP);"

# Opção 3: Reset completo
docker compose down -v postgres-order
docker compose up -d postgres-order
```

---

### **❌ "Duplicate key value violates unique constraint"**

**Sintomas:**
```
ERROR: duplicate key value violates unique constraint "orders_pkey"
```

**Causa:** Evento foi reprocessado 2x; IDs não são únicos.

**Diagnóstico:**
```bash
# Ver registro duplicado
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "SELECT id, COUNT(*) FROM orders GROUP BY id HAVING COUNT(*) > 1;"
```

**Solução:**
```bash
# Opção 1: Deletar duplicata
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM orders WHERE id = '<id>' AND created_at < NOW() - INTERVAL '1 hour' LIMIT 1;"

# Opção 2: Ensegurar que eventId foi registrado (previne futuros)
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "INSERT INTO processed_events (event_id, processed_at) VALUES ('<event-id>', NOW());"
```

---

### **❌ "Out of shared memory" (PostgreSQL)**

**Sintomas:**
```
FATAL: could not create shared memory segment: No space left on device
```

**Causa:** Disco cheio; ou muitas conexões.

**Diagnóstico:**
```bash
# Ver uso de disco
docker exec postgres-order df -h /var/lib/postgresql/data

# Ver conexões ativas
docker exec postgres-order psql -U postgres -d postgres -c \
  "SELECT datname, COUNT(*) FROM pg_stat_activity GROUP BY datname;"

# Ver max_connections config
docker exec postgres-order psql -U postgres -d postgres -c \
  "SHOW max_connections;"
```

**Solução:**
```bash
# Opção 1: Limpar old logs
docker exec postgres-order pg_archivecleanup -d /var/lib/postgresql/data 0000000100000000000000FF

# Opção 2: Fechar conexões idle
docker exec postgres-order psql -U postgres -d postgres -c \
  "SELECT pg_terminate_backend(pid) FROM pg_stat_activity 
   WHERE state = 'idle' AND query_start < NOW() - INTERVAL '1 hour';"

# Opção 3: Vacuum
docker exec postgres-order psql -U postgres -d order_db -c "VACUUM FULL;"

# Opção 4: Aumentar max_connections em docker-compose.yml
# command: postgres -c max_connections=200
```

---

## 🔀 Problemas de Sagas (Fluxo)

### **❌ "Saga travada: pedido em PENDING depois de 5 min"**

**Causa:** Payment.Worker não consumiu OrderCreated; ou falhou silenciosamente.

**Diagnóstico:**
```bash
# 1. Verificar se pedido existe
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "SELECT id, status, created_at FROM orders WHERE id = 'order-123';"

# 2. Verificar se OrderCreated foi publicado
docker exec kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --from-beginning \
  --timeout-ms 5000 | grep "order-123"

# 3. Ver logs do Payment Worker
docker compose logs payment-worker | grep -i "error\|exception\|orderId"

# 4. Verificar lag do consumer
docker exec kafka /opt/kafka/bin/kafka-consumer-groups.sh \
  --bootstrap-server localhost:9092 \
  --group payment-service \
  --describe
```

**Solução:**
```bash
# Opção 1: Se OrderCreated não foi publicado → outbox travado
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "SELECT * FROM outbox_messages WHERE event_type = 'OrderCreated' LIMIT 5;"

# Se houver registros velhos (> 5 min), limpar
docker exec -it postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM outbox_messages WHERE event_type = 'OrderCreated' AND created_at < NOW() - INTERVAL '5 minutes';"

# Forçar republish criando novo evento
docker exec order-api curl -X POST http://localhost:5101/orders \
  -H "Content-Type: application/json" \
  -d '{"orderId": "order-123", "customerId": "cust-001", ...}'

# Opção 2: Se Payment Worker não está consumindo
docker compose restart payment-worker

# Opção 3: Se há erro no handler, ver logs detalhados
docker compose logs -f payment-worker --grep "ApprovePaymentCommandHandler"
```

---

### **❌ "Saga com status divergente: Order PENDING mas Payment APPROVED"**

**Causa:** Idempotência falhou; evento foi processado 2x com resultados diferentes.

**Diagnóstico:**
```bash
# 1. Ver timeline de eventos (SagaDashboard)
curl -s http://localhost:5105/sagas/saga-77f0 | jq '.events | sort_by(.occurredAt)'

# 2. Ver registros processed_events (deve ter eventId)
docker exec postgres-order psql -U postgres -d order_db -c \
  "SELECT event_id, processed_at FROM processed_events ORDER BY processed_at DESC LIMIT 10;"

# 3. Ver correlationId em logs
docker compose logs payment-worker | grep "saga-77f0"
```

**Solução:**
```bash
# Opção 1: Verificar se eventId foi registrado (idempotência)
docker exec postgres-order psql -U postgres -d order_db -c \
  "SELECT * FROM processed_events WHERE event_id = '<guid-do-evento>';"

# Se não existe, adicionar (previne reprocessamento)
docker exec postgres-order psql -U postgres -d order_db -c \
  "INSERT INTO processed_events (event_id, processed_at) VALUES ('<guid>', NOW());"

# Opção 2: Replay do evento (delete processed_events + reiniciar consumer)
docker exec postgres-order psql -U postgres -d order_db -c \
  "DELETE FROM processed_events WHERE event_id = '<guid>';"

docker compose restart payment-worker

# Opção 3: Se dados estão inconsistentes, manual fix
# Order PENDING → UPDATE orders SET status = 'PAYMENT_APPROVED' WHERE id = 'order-123';
```

---

### **❌ "Saga com compensação incompleta: ordem cancelada mas dinheiro não reembolsado"**

**Causa:** Payment.Worker não consumiu StockRejected; ou refund falhou.

**Diagnóstico:**
```bash
# 1. Ver se StockRejected foi publicado
docker exec kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 \
  --topic stock.rejected \
  --from-beginning \
  --timeout-ms 5000 | grep "order-123"

# 2. Ver se Payment foi reembolsado
docker exec -it postgres-payment psql -U postgres -d payment_db -c \
  "SELECT id, status FROM payments WHERE order_id = '<order-id>';"

# 3. Ver logs de refund
docker compose logs payment-worker | grep -i "refund\|compensation"
```

**Solução:**
```bash
# Opção 1: Se StockRejected não foi publicado → Stock.Worker problem
docker compose logs stock-worker | grep -i "error\|exception"

docker compose restart stock-worker

# Opção 2: Se Payment não reembolsou → Payment.Worker problem
# Manual refund via gateway
docker exec -it postgres-payment psql -U postgres -d payment_db -c \
  "UPDATE payments SET status = 'Refunded' WHERE order_id = '<order-id>' AND status = 'Approved';"

# Opção 3: Re-trigger compensação
# Republish StockRejected
docker exec kafka /opt/kafka/bin/kafka-console-producer.sh \
  --broker-list localhost:9092 \
  --topic stock.rejected \
  --property key.separator=: \
  --property parse.key=true \
  <<< 'order-123:{"orderId":"order-123","correlationId":"saga-77f0",...}'
```

---

## ⚡ Problemas de Performance

### **❌ "Sagas lentas: latência > 60s (esperado ~10s)"**

**Causa:** Kafka lento; Postgres lento; ou workers congestionados.

**Diagnóstico:**
```bash
# 1. Medir latência fim-a-fim
# (via SagaDashboard timeline)
curl -s http://localhost:5105/sagas/saga-77f0 | jq '.events[] | {eventType, occurredAt}'

# Calcular: última event time - primeira event time = latência saga

# 2. Medir latência Kafka (consumer lag)
docker exec kafka /opt/kafka/bin/kafka-consumer-groups.sh \
  --bootstrap-server localhost:9092 \
  --group payment-service \
  --describe

# Se LAG > 100 → Kafka/consumers atrasados

# 3. Medir latência DB
docker compose logs payment-api | grep -i "database.*ms"

# 4. Medir CPU/Memory
docker stats order-api payment-worker
```

**Solução:**
```bash
# Opção 1: Kafka lento → aumentar partições
docker exec kafka /opt/kafka/bin/kafka-topics.sh \
  --bootstrap-server localhost:9092 \
  --topic order.created \
  --alter \
  --partitions 6  # de 3 para 6

# E escalar workers
docker compose up -d --scale payment-worker=2

# Opção 2: DB lento → criar índice
docker exec postgres-payment psql -U postgres -d payment_db -c \
  "CREATE INDEX idx_payments_order_id ON payments(order_id);"

# Opção 3: Worker congestionado → aumentar replicas
docker compose up -d --scale payment-worker=3

# Opção 4: Aumentar recursos
# docker-compose.yml → services.payment-worker.deploy.resources.limits.cpus
```

---

### **❌ "Memory leak: containers crescendo continuamente"**

**Sintomas:**
```
docker stats → MEMORY crescendo 1% a cada minuto
```

**Causa:** Event handlers retendo referências; conexões DB não fechadas; ou buffer Kafka crescendo.

**Diagnóstico:**
```bash
# Ver memory usage histórico
docker stats --no-stream payment-worker

# Profiling (se tiver acesso a métricas internos)
# .NET Memory Profiler
```

**Solução:**
```bash
# Opção 1: Restart cíclico (workaround temporário)
# docker-compose.yml adicionar health check + restart policy
services:
  payment-worker:
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:5102/health"]
      interval: 30s
      timeout: 10s
      retries: 3
    restart: unless-stopped

# Opção 2: Aumentar memória limit
# docker-compose.yml
deploy:
  resources:
    limits:
      memory: 1024M

# Opção 3: Investigar código
# Procure por: .Subscribe() sem .Dispose(), List<> crescendo, caches não limitados
```

---

## 📊 Problemas de Logs & Observabilidade

### **❌ "Logs vazio/missing: não consigo rastrear saga"**

**Sintomas:**
```
Correlação ID não aparece nos logs
```

**Diagnóstico:**
```bash
# 1. Verificar se Serilog está configurado
docker compose logs order-api | head -20 | grep -i "serilog\|appsettings"

# 2. Procurar por correlationId em logs
docker compose logs | grep "saga-77f0"

# 3. Verificar nível de log (pode estar em Debug, não exibido)
docker compose logs --grep "LogLevel\|Serilog"
```

**Solução:**
```bash
# Opção 1: Aumentar verbosidade de logs
# appsettings.json
"Serilog": {
  "MinimumLevel": "Debug"  // ou "Trace"
}

docker compose up -d --build

# Opção 2: Procurar em arquivo (não console)
docker exec order-api cat /app/logs/*.log | grep "saga-77f0"

# Opção 3: Usar ELK Stack (Elasticsearch) para logs centralizados
# docker-compose.yml adicionar elasticsearch + logstash
```

---

### **❌ "Métricas não exportando para Prometheus"**

**Sintomas:**
```
curl http://localhost:5101/metrics → 404 Not Found
```

**Causa:** Prometheus exporter não registrado; ou endpoint diferente.

**Diagnóstico:**
```bash
# Ver endpoints disponíveis
docker exec order-api curl -s http://localhost:5101/ | grep -i "metrics\|health"

# Verificar app config
docker compose logs order-api | grep -i "prometheus\|exporter"
```

**Solução:**
```bash
# Opção 1: Registrar prometheus exporter (Program.cs)
builder.Services.AddPrometheusMetrics();
app.MapMetricsEndpoint();

# Opção 2: Usar endpoint customizado
# app.MapMetrics("/prometheus");

# Opção 3: Verificar ACL/firewall
docker exec order-api curl -s http://localhost:5101/prometheus

# Recompilar e reiniciar
docker compose up -d --build order-api
```

---

## 🧪 Problemas de Testes

### **❌ "Integration test fails: 'Docker is not running'"**

**Sintomas:**
```
System.ArgumentException: Docker is either not running or misconfigured
```

**Causa:** Docker daemon offline; ou acesso negado.

**Diagnóstico:**
```bash
docker ps  # Deve funcionar
```

**Solução:**
```bash
# Opção 1: Iniciar Docker
# Abrir Docker Desktop (Windows/macOS)
# ou: sudo systemctl start docker (Linux)

# Opção 2: Verificar permissões (Linux)
sudo usermod -aG docker $USER
newgrp docker

# Opção 3: Rodar testes sem containers (unit tests apenas)
dotnet test tests/Order.UnitTests/Order.UnitTests.csproj
```

---

### **❌ "Test timeout: Testcontainers demorando muito"**

**Sintomas:**
```
Test timed out after 30000ms
```

**Causa:** Pull de imagem lenta; ou postgres startup lento.

**Solução:**
```bash
# Opção 1: Aumentar timeout
[Fact(Timeout = 120000)]  // 2 minutos
public async Task MyTest() { ... }

# Opção 2: Pre-pull imagem
docker pull postgres:16-alpine

# Opção 3: Usar cache local
// Testcontainers.Core.Properties.Image.DefaultRegistry = "localhost:5000";
```

---

## 📊 Matriz de Diagnóstico Rápido

| Sintoma | Comando | Solução |
|---------|---------|---------|
| **"Connection refused" porta 5101** | `docker ps \| grep order-api` | `docker compose restart order-api` |
| **"Cannot reach Kafka"** | `docker exec kafka kafka-topics.sh --list` | `docker compose restart kafka` |
| **"Table not found"** | `docker exec postgres-order psql -c "\dt"` | `docker compose restart order-api` |
| **"Duplicate key"** | `docker exec postgres-order psql -c "SELECT COUNT(*) FROM orders"` | Deletar row ou aplicar eventId a processed_events |
| **Saga travada** | `docker exec kafka kafka-consumer-groups.sh --describe` | Ver lag; reiniciar worker |
| **Sagas lentas** | `curl http://localhost:5105/sagas/{id}` | Aumentar partições; escalar workers |
| **Memory leak** | `docker stats` | Aumentar limite; revisar código |
| **Logs vazios** | `docker compose logs \| grep saga-id` | Aumentar log level em appsettings.json |
| **Metrics 404** | `curl http://localhost:5101/metrics` | Registrar prometheus exporter |
| **Test timeout** | `docker pull postgres:16-alpine` | Aumentar timeout em `[Fact(Timeout=120000)]` |

---

## 🚨 Quando Escalar para Platform Team

Se após seguir este guia o problema persiste:

1. **Coletar informações:**
   ```bash
   docker compose logs --tail=500 > logs.txt
   docker ps > containers.txt
   docker stats --no-stream > stats.txt
   ```

2. **Criar issue com:**
   - Sintoma exato
   - Passos para reproduzir
   - Arquivos acima
   - Timestamp do erro

3. **Contato:** Slack #oncall ou uira.peixoto@gmail.com

---

**Última revisão:** 2026-08-23  
**Próxima atualização:** 2026-09-23
