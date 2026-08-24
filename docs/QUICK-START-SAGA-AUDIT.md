# Quick Start - Auditoria de Saga com MCP

## 1. Iniciar Ambiente

```bash
# Do diretório raiz do projeto
docker compose up --build
```

Espere até que PostgreSQL e Kafka estejam prontos. Você verá:
- `postgres_1` rodando
- Kafka Health Check verde
- Todos os serviços (Order, Payment, Stock, Shipping, SagaDashboard) rodando

## 2. Compilar o MCP

```bash
cd src/SagaAudit.Mcp
dotnet build
```

## 3. Registrar no Claude

### Opção A: Usar settings.json (Recomendado)

1. Abra `~/.claude/settings.json` (ou `%APPDATA%\.claude\settings.json` no Windows)
2. Se não existir, crie um novo arquivo
3. Copie o conteúdo de `docs/claude-settings-mcp-example.json`
4. Ajuste o caminho se necessário:
   ```json
   {
     "mcpServers": {
       "saga-audit": {
         "command": "dotnet",
         "args": [
           "run",
           "--project",
           "D:\\seu\\caminho\\PocSagaCoreografada\\src\\SagaAudit.Mcp\\SagaAudit.Mcp.csproj",
           "--no-build"
         ]
       }
     }
   }
   ```

### Opção B: Usar Claude Web/Desktop

1. Abra Claude Code (claude.ai/code ou desktop app)
2. Vá para Settings → MCP
3. Clique "Add Server"
4. Nome: `saga-audit`
5. Command: `dotnet`
6. Arguments:
   ```
   run
   --project
   D:\seu\caminho\PocSagaCoreografada\src\SagaAudit.Mcp\SagaAudit.Mcp.csproj
   --no-build
   ```

## 4. Testar o Fluxo Manualmente

### A. Criar um Pedido

```bash
curl -X POST http://localhost:5101/orders \
  -H "Content-Type: application/json" \
  -d '{
    "description": "Test Order",
    "items": [
      {"sku": "SKU-001", "quantity": 2}
    ],
    "totalAmount": 199.99
  }'
```

Anote o `id` retornado (ex: `550e8400-e29b-41d4-a716-446655440000`).

### B. Aguardar Processamento

Espere ~5 segundos para que o fluxo processe (Order → Payment → Stock → Shipping).

### C. Verificar no Claude

Abra Claude Code e envie:

```
@claude Verifique o status completo do pedido 550e8400-e29b-41d4-a716-446655440000
```

Claude usará as ferramentas do MCP para retornar:

```
Status Completo da Saga:

Order Service:
- ID: 550e8400-e29b-41d4-a716-446655440000
- Status: Approved
- Total: 199.99
- Criado em: 2026-08-24T10:00:00Z

Payment Service:
- Payment ID: 550e8400-e29b-41d4-a716-446655440001
- Status: Approved
- Amount: 199.99
- Transaction ID: TXN123

Stock Service:
- Reservation ID: 550e8400-e29b-41d4-a716-446655440002
- Status: Reserved
- SKU-001: 2 unidades

Shipping Service:
- Shipment ID: 550e8400-e29b-41d4-a716-446655440003
- Status: Scheduled
- Tracking: TRACK123
```

## 5. Diagnosticar Problemas

### Caso: Pagamento não foi aprovado

```
@claude Por que o pedido 550e8400-e29b-41d4-a716-446655440000 não tem pagamento aprovado?
```

Claude vai:
1. Verificar se o pedido existe
2. Verificar se há registro de pagamento
3. Listar mensagens pendentes no outbox do Payment
4. Listar eventos processados do Payment

### Caso: Mensagens presas

```
@claude Quais mensagens estão presas no outbox?
```

Claude vai listar mensagens com `published_at = null` em todos os serviços.

### Caso: Rastrear um evento específico

```
@claude O evento PaymentApproved foi processado pelo Stock Service?
```

Claude vai:
1. Listar eventos processados do Stock Service
2. Procurar por `PaymentApproved`

## 6. Estrutura do MCP

```
SagaAudit.Mcp/
├── Program.cs              # Entry point
├── SagaAuditService.cs     # Servidor MCP + tools
├── SagaAudit.Mcp.csproj    # Project file
└── README.md               # Documentação
```

## 7. Ferramentas Disponíveis

| Ferramenta | Descrição | Exemplo |
|---|---|---|
| `check_order_status` | Status do pedido | `check_order_status("550e8400-...")` |
| `check_payment_status` | Status do pagamento | `check_payment_status("550e8400-...")` |
| `check_stock_reservation` | Reserva de estoque | `check_stock_reservation("550e8400-...")` |
| `check_shipment_status` | Status de envio | `check_shipment_status("550e8400-...")` |
| `check_order_events` | Todos os eventos | `check_order_events("550e8400-...")` |
| `get_saga_flow_status` | Fluxo completo | `get_saga_flow_status("550e8400-...")` |
| `list_pending_outbox_messages` | Mensagens não publicadas | `list_pending_outbox_messages("payment")` |
| `check_processed_events` | Eventos processados | `check_processed_events("stock")` |

## 8. Exemplos de Consultas

### Ver tudo de um pedido
```
Mostre o status completo da saga para o pedido XYZ
```

### Diagnosticar travamento
```
O Stock Service processou todos os PaymentApproved?
```

### Ver fila de mensagens
```
Há mensagens aguardando publicação no Payment Service?
```

### Timeline
```
Crie uma timeline dos eventos do pedido XYZ
```

## Troubleshooting

### MCP não aparece em Claude
1. Verifique se o arquivo `settings.json` está em `~/.claude/`
2. Reinicie Claude Code completamente
3. Verifique o caminho no settings.json (sem espaços, caminhos absolutos)

### PostgreSQL não conecta
1. Verifique: `docker compose ps`
2. Se postgres não está up: `docker compose restart postgres`
3. Verifique se portas estão livres: `netstat -an | grep 5432`

### Erro de banco não encontrado
1. Verifique: `docker compose logs postgres`
2. Recompile: `docker compose up --build`

### MCP trava ou fica lento
1. Limite de conexões PostgreSQL atingido
2. Solução: reinicie containers: `docker compose restart`

## Próximas Etapas

1. Teste criar múltiplos pedidos simultâneos
2. Teste injetar falhas (ex: rejeitar pagamento)
3. Teste parar um serviço e ver como fica a saga
4. Crie scripts de teste automatizados

## Notas

- MCP roda no mesmo processo que Claude
- Não requer servidor HTTP separado
- Usa stdin/stdout com JSON-RPC
- Conexões PostgreSQL pooled automaticamente
- Ideal para auditoria em desenvolvimento/staging
