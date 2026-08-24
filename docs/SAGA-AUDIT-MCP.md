# Auditoria da Saga com MCP

## Visão Geral

O `SagaAudit.Mcp` é um servidor MCP (Model Context Protocol) que permite ao Claude auditar e debugar o fluxo completo da saga de pedidos, pagamentos, estoque e envios.

## Arquitetura

```
Claude Code
    ↓
MCP Protocol (JSON-RPC via stdio)
    ↓
SagaAudit.Mcp Server
    ↓
PostgreSQL (order_db, payment_db, stock_db, shipping_db)
```

## Ferramentas Disponíveis

### 1. `check_order_status(orderId)`
Consulta o status de um pedido.

**Entrada:**
```json
{
  "orderId": "550e8400-e29b-41d4-a716-446655440000"
}
```

**Saída:**
```json
[{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Approved",
  "total_amount": 199.99,
  "created_at": "2026-08-24T10:00:00Z"
}]
```

### 2. `check_payment_status(orderId)`
Consulta o status de pagamento associado a um pedido.

### 3. `check_stock_reservation(orderId)`
Consulta a reserva de estoque para um pedido.

### 4. `check_shipment_status(orderId)`
Consulta o status do envio de um pedido.

### 5. `check_order_events(orderId)`
Agregado: retorna o estado em todos os serviços para um pedido.

**Saída:**
```json
{
  "order": [...],      // Do Order Service
  "payment": [...],    // Do Payment Service
  "stock": [...],      // Do Stock Service
  "shipment": [...]    // Do Shipping Service
}
```

### 6. `get_saga_flow_status(orderId)`
Análise completa do fluxo da saga (convenção: Order → Payment → Stock → Shipping).

### 7. `list_pending_outbox_messages(service)`
Lista mensagens no outbox que ainda não foram publicadas.

**Entrada:**
```json
{
  "service": "payment"  // "order" | "payment" | "stock" | "shipping"
}
```

**Saída:**
```json
[{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "event_id": "550e8400-e29b-41d4-a716-446655440003",
  "event_type": "PaymentApproved",
  "topic": "payment.events",
  "payload": "{...json payload...}",
  "created_at": "2026-08-24T10:01:00Z",
  "published_at": null
}]
```

### 8. `check_processed_events(service)`
Lista eventos processados (idempotência) por um serviço.

**Saída:**
```json
[
  {
    "event_id": "550e8400-e29b-41d4-a716-446655440003",
    "event_type": "OrderCreated",
    "processed_at": "2026-08-24T10:00:30Z"
  }
]
```

## Instalação

### Pré-requisitos

1. **PostgreSQL** rodando localmente (ou via Docker)
2. **Bancos de dados** criados:
   - `order_db`
   - `payment_db`
   - `stock_db`
   - `shipping_db`
3. **Credenciais** padrão: `postgres:postgres`
4. **Porta**: 5432

#### Usar Docker

```bash
cd D:\desenvolvimento\dotnet\PocSagaCoreografada
docker compose up
```

Isso inicia:
- PostgreSQL com os 4 bancos de dados
- Kafka (para o fluxo da saga funcionar)
- Todos os serviços (Order, Payment, Stock, Shipping, SagaDashboard)

### Compilar o MCP

```bash
cd src/SagaAudit.Mcp
dotnet build
```

### Registrar no Claude Code

Adicione ao arquivo `~/.claude/settings.json` (crie se não existir):

```json
{
  "mcpServers": {
    "saga-audit": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "D:\\desenvolvimento\\dotnet\\PocSagaCoreografada\\src\\SagaAudit.Mcp\\SagaAudit.Mcp.csproj",
        "--no-build"
      ]
    }
  }
}
```

**Nota:** Ajuste o caminho conforme seu ambiente.

## Uso

### No Claude Code

Uma vez registrado, Claude terá acesso às ferramentas do MCP:

```
@claude Verifique o fluxo do pedido 550e8400-e29b-41d4-a716-446655440000
```

Claude usará automaticamente as ferramentas para consultar:
1. Order Service
2. Payment Service
3. Stock Service
4. Shipping Service

E fornecerá um relatório sobre o estado completo da saga.

### Cenários Comuns

#### Diagnóstico: "Por que o pagamento não foi aprovado?"

```
Claude: Verifique por que o pedido 550e8400-e29b-41d4-a716-446655440000 não tem pagamento aprovado.

Claude usará:
1. check_order_status() → vê o pedido existe
2. check_payment_status() → vê se há pagamento
3. list_pending_outbox_messages("payment") → vê se há PaymentApproved pendente
4. check_processed_events("payment") → vê se OrderCreated foi processado
```

#### Diagnóstico: "Há mensagens presas no outbox?"

```
Claude: Liste as mensagens pendentes em todos os serviços

Claude usará:
1. list_pending_outbox_messages("order")
2. list_pending_outbox_messages("payment")
3. list_pending_outbox_messages("stock")
4. list_pending_outbox_messages("shipping")
```

#### Diagnóstico: "Qual é o estado de cada etapa?"

```
Claude: Mostre o estado completo da saga para o pedido 550e8400-e29b-41d4-a716-446655440000

Claude usará:
1. get_saga_flow_status(orderId)
   → Retorna: order, payment, stock, shipment
```

## Estrutura de Dados

### Tabelas Consultadas

#### Order Service
- `orders` - status do pedido
- `outbox_messages` - eventos a publicar
- `processed_events` - eventos recebidos

#### Payment Service
- `payments` - status do pagamento
- `outbox_messages` - PaymentApproved/PaymentFailed
- `processed_events` - OrderCreated, StockRejected processados

#### Stock Service
- `stock_reservations` - reservas de estoque
- `outbox_messages` - StockReserved/StockRejected
- `processed_events` - PaymentApproved processado

#### Shipping Service
- `shipments` - status de envios
- `outbox_messages` - ShipmentScheduled/ShipmentFailed
- `processed_events` - StockReserved processado

## Entender o Fluxo

```
1. Order Created
   ↓ (outbox → kafka)
   
2. OrderCreated recebido em Payment
   ↓ (comando ApprovePayment)
   → Payment created (Pending)
   ↓ (gateway charge)
   → Payment Approved (ou Failed)
   ↓ (outbox → kafka)
   
3. PaymentApproved recebido em Stock
   ↓ (comando ReserveStock)
   → StockReservation created
   ↓ (outbox → kafka)
   
4. StockReserved recebido em Shipping
   ↓ (comando ScheduleShipment)
   → Shipment created
   ↓ (outbox → kafka)
```

Se o fluxo travar em qualquer ponto, use as ferramentas do MCP para identificar:
- Qual serviço tem pendências no outbox?
- Qual serviço não processou o evento esperado?
- Há erros de idempotência (event_id duplicado)?

## Troubleshooting

### "Connection refused"
- Verifique se PostgreSQL está rodando: `docker compose up`
- Verifique se os bancos existem: `docker compose logs postgres`

### "MCP server not found"
- Verifique o path no `settings.json`
- Reinicie Claude Code

### "Database does not exist"
- Execute migrations em cada serviço
- Ou use `docker compose up --build`

## Desenvolvimento

Para modificar ou estender o MCP:

1. Edite `src/SagaAudit.Mcp/SagaAuditService.cs`
2. Adicione novas ferramentas ao dicionário `_tools`
3. Recompile: `dotnet build`
4. Reinicie Claude Code

Exemplo: adicionar uma ferramenta para listar todos os eventos de um serviço:

```csharp
_tools.Add("list_all_events", ListAllEvents);

private async Task<object> ListAllEvents(JObject args)
{
    var service = args["service"]?.Value<string>()?.ToLower();
    var db = new DatabaseConnector(service);
    return await db.QueryAsync(
        "SELECT * FROM processed_events ORDER BY processed_at DESC",
        null
    );
}
```

## Roadmap

- [ ] Relatórios HTML exportáveis
- [ ] Integração com Grafana
- [ ] Alertas automáticos para mensagens presas
- [ ] Retry automático de mensagens falhadas
- [ ] Timeline visual do fluxo da saga
