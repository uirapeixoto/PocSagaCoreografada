# SagaAudit MCP - Servidor para Auditoria de Saga

Um servidor MCP (Model Context Protocol) que fornece ferramentas para Claude auditar e verificar o fluxo completo da saga de pedidos.

## Funcionalidades

### Ferramentas Disponíveis

1. **check_order_status** - Verifica o status de um pedido no Order Service
2. **check_payment_status** - Verifica o status de um pagamento no Payment Service
3. **check_stock_reservation** - Verifica a reserva de estoque no Stock Service
4. **check_shipment_status** - Verifica o status do envio no Shipping Service
5. **check_order_events** - Lista eventos relacionados a um pedido em todos os serviços
6. **get_saga_flow_status** - Obtém o status completo do fluxo (Order → Payment → Stock → Shipping)
7. **list_pending_outbox_messages** - Lista mensagens pendentes no outbox de um serviço
8. **check_processed_events** - Lista eventos processados por um serviço

## Como Compilar

```bash
cd src/SagaAudit.Mcp
dotnet build
```

## Como Executar

```bash
dotnet run
```

O servidor ficará ouvindo em stdin/stdout, pronto para receber requisições JSON-RPC do Claude.

## Configuração no Claude

### Windows PowerShell

Adicione ao `~/.claude/settings.json` (ou crie o arquivo):

```json
{
  "mcpServers": {
    "saga-audit": {
      "command": "dotnet",
      "args": ["run", "--project", "D:\\desenvolvimento\\dotnet\\PocSagaCoreografada\\src\\SagaAudit.Mcp\\SagaAudit.Mcp.csproj"]
    }
  }
}
```

## Uso com Claude

Uma vez configurado, você pode usar o MCP no Claude Code ou na web:

```
@claude Verifique o status completo do pedido ABC123
```

Claude usará as ferramentas do MCP para:
1. Consultar o status do Order Service
2. Consultar o status do Payment Service
3. Verificar a reserva de Stock
4. Verificar o status de Shipping

## Exemplos de Consultas

### Verificar fluxo completo
```
Verifique o fluxo completo para o pedido 550e8400-e29b-41d4-a716-446655440000
```

### Verificar mensagens pendentes
```
Liste as mensagens pendentes no outbox do serviço Payment
```

### Verificar eventos processados
```
Quais eventos foram processados pelo serviço Stock?
```

## Pré-requisitos

- PostgreSQL rodando com as bases de dados: `order_db`, `payment_db`, `stock_db`, `shipping_db`
- Credenciais padrão: `postgres:postgres`
- Conexão localhost:5432

Para ambiente Docker (docker-compose):
```bash
docker compose up
```

## Estrutura das Respostas

Cada ferramenta retorna dados estruturados das tabelas dos serviços:

### Pedidos
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Approved",
  "total_amount": 199.99,
  "created_at": "2026-08-24T10:00:00Z"
}
```

### Pagamentos
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440001",
  "order_id": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Approved",
  "amount": 199.99,
  "transaction_id": "TXN123",
  "created_at": "2026-08-24T10:01:00Z"
}
```

### Mensagens Pendentes no Outbox
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440002",
  "event_id": "550e8400-e29b-41d4-a716-446655440003",
  "event_type": "PaymentApproved",
  "topic": "payment.events",
  "payload": "{...}",
  "created_at": "2026-08-24T10:01:00Z",
  "published_at": null
}
```

## Diagnóstico de Problemas

### Fluxo parado em alguma etapa?
1. Use `check_order_events` para ver os registros em cada serviço
2. Use `list_pending_outbox_messages` para verificar se há mensagens que não foram publicadas
3. Use `check_processed_events` para confirmar quais eventos foram processados

### Exemplo de Diagnóstico
```
check_order_events(550e8400-e29b-41d4-a716-446655440000)
→ Vê se order, payment, stock e shipment têm registros

list_pending_outbox_messages("payment")
→ Vê se há PaymentApproved aguardando publicação

check_processed_events("stock")
→ Vê se PaymentApproved foi processado
```
