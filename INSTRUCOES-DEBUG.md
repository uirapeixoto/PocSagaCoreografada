# 🔍 Como Debugar no Visual Studio

Criamos um `docker-compose.infra.yml` contendo APENAS a infraestrutura (Kafka + PostgreSQL) para você debugar os serviços no Visual Studio.

## 1️⃣ Iniciar Infraestrutura

No WSL ou terminal, execute:

```bash
cd /mnt/d/desenvolvimento/dotnet/PocSagaCoreografada
docker compose -f docker-compose.infra.yml up -d
```

Ou via PowerShell:
```powershell
cd D:\desenvolvimento\dotnet\PocSagaCoreografada
wsl docker compose -f docker-compose.infra.yml up -d
```

## 2️⃣ Verificar Status

```bash
docker compose -f docker-compose.infra.yml ps
```

Espere até que todos os containers estejam em `Up` state:
- ✓ kafka
- ✓ schema-registry
- ✓ kafka-ui
- ✓ postgres-order
- ✓ postgres-payment
- ✓ postgres-stock
- ✓ postgres-shipping
- ✓ postgres-saga-dashboard

## 3️⃣ Abrir Visual Studio

Abra a solução `PocSagaCoreografada.slnx` e execute os serviços:

### Serviços para rodar:

**APIs (HTTPs - port 5100-5104):**
- Order.Api (port 5101)
- Payment.Api (port 5102)
- Stock.Api (port 5103)
- Shipping.Api (port 5104)
- SagaDashboard.Api (port 5105)

**Workers (background services):**
- Order.Worker
- Payment.Worker
- Stock.Worker
- Shipping.Worker
- SagaDashboard.Worker

### Como executar no VS:

1. Clique direito na solution
2. Selecione "Set Startup Projects"
3. Escolha "Multiple startup projects"
4. Marque os serviços que quer rodar
5. Clique "Start Debugging" (F5)

**Ou execute um por um:**
- Clique direito em `Order.Api` → Debug → Start new instance
- Clique direito em `Payment.Worker` → Debug → Start new instance
- Etc.

## 4️⃣ Conexões de Banco de Dados

Configure suas connection strings para:

```
Host=localhost;Port=5433;Database=order_db;Username=postgres;Password=postgres
Host=localhost;Port=5434;Database=payment_db;Username=postgres;Password=postgres
Host=localhost;Port=5435;Database=stock_db;Username=postgres;Password=postgres
Host=localhost;Port=5436;Database=shipping_db;Username=postgres;Password=postgres
Host=localhost;Port=5437;Database=saga_dashboard_db;Username=postgres;Password=postgres
```

As connection strings já estão configuradas em `appsettings.json` de cada serviço.

## 5️⃣ Kafka & Monitoramento

**Kafka UI:** http://localhost:8080

Você pode:
- Ver os tópicos criados
- Monitorar mensagens
- Verificar consumer groups
- Rastrear eventos da saga

## 6️⃣ Testar a Saga

### Criar um Pedido:

```bash
curl -X POST http://localhost:5101/orders \
  -H "Content-Type: application/json" \
  -d '{
    "description": "Test Order",
    "items": [{"sku": "SKU-001", "quantity": 2}],
    "totalAmount": 199.99
  }'
```

Copie o `orderId` retornado.

### Monitorar o Fluxo:

1. **Kafka UI** (http://localhost:8080):
   - Vá para "Topics"
   - Observe as mensagens sendo criadas e consumidas

2. **Breakpoints no VS**:
   - Abra o handler de cada comando
   - Configure breakpoints
   - Siga o fluxo passo a passo

3. **Banco de Dados**:
   - Conecte com pgAdmin ou DBeaver
   - Verifique os registros em cada serviço

## 7️⃣ Parar Infraestrutura

Quando terminar:

```bash
docker compose -f docker-compose.infra.yml down
```

Para remover dados também:

```bash
docker compose -f docker-compose.infra.yml down -v
```

## 🐛 Troubleshooting

### "Connection refused" ao conectar ao banco

- Verifique se os containers estão rodando: `docker compose -f docker-compose.infra.yml ps`
- Verifique se a porta está correta no connection string
- Tente: `docker compose -f docker-compose.infra.yml restart postgres-order`

### Kafka não conecta

- Verifique: `docker compose -f docker-compose.infra.yml logs kafka` (últimas linhas)
- Reinicie: `docker compose -f docker-compose.infra.yml restart kafka`
- Se persistir, remova e recrie: `docker compose -f docker-compose.infra.yml down -v && docker compose -f docker-compose.infra.yml up -d`

### Migrações não rodaram

Cada API (`*.Api`) roda `Database.MigrateAsync()` no startup:
- Abra a API no VS e deixe rodar um pouco
- Verifique os logs da API
- As tabelas serão criadas automaticamente

## 📝 Notas

- Todos os dados em Docker são persistentes nos volumes
- A saga funciona completamente: Order → Payment → Stock → Shipping
- Você pode debugar cada etapa individualmente
- Os logs no VS mostram o fluxo completo
- Kafka UI é ótimo para entender o fluxo de eventos

## 🎯 Próximas Etapas

1. Execute a infraestrutura
2. Abra o VS e rode os serviços
3. Crie um pedido via curl
4. Configure breakpoints nos handlers
5. Siga o fluxo através da saga
6. Monitore no Kafka UI
7. Verifique os dados no banco

---

**Dúvidas?** Verifique os logs com:
```bash
docker compose -f docker-compose.infra.yml logs -f [service-name]
```

Exemplo:
```bash
docker compose -f docker-compose.infra.yml logs -f kafka
docker compose -f docker-compose.infra.yml logs -f postgres-payment
```
