using System.Text.Json;
using System.Text.Json.Serialization;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace SagaAudit.Mcp;

public sealed class SagaAuditService
{
    private readonly Dictionary<string, Func<JObject, Task<object>>> _tools;
    private int _nextId = 1;

    public SagaAuditService()
    {
        _tools = new Dictionary<string, Func<JObject, Task<object>>>
        {
            { "check_order_status", CheckOrderStatus },
            { "check_payment_status", CheckPaymentStatus },
            { "check_stock_reservation", CheckStockReservation },
            { "check_shipment_status", CheckShipmentStatus },
            { "check_order_events", CheckOrderEvents },
            { "get_saga_flow_status", GetSagaFlowStatus },
            { "list_pending_outbox_messages", ListPendingOutboxMessages },
            { "check_processed_events", CheckProcessedEvents }
        };
    }

    public async Task StartAsync()
    {
        await HandleRequests();
    }

    private async Task HandleRequests()
    {
        using var reader = new StreamReader(Console.OpenStandardInput());
        using var writer = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };

        while (true)
        {
            try
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrEmpty(line))
                    continue;

                var request = JObject.Parse(line);
                var response = await ProcessRequest(request);

                var json = JsonConvert.SerializeObject(response);
                await writer.WriteLineAsync(json);
            }
            catch (Exception ex)
            {
                var errorResponse = new
                {
                    jsonrpc = "2.0",
                    error = new
                    {
                        code = -32603,
                        message = $"Internal error: {ex.Message}"
                    },
                    id = _nextId
                };
                var json = JsonConvert.SerializeObject(errorResponse);
                await Console.Error.WriteLineAsync(json);
            }
        }
    }

    private async Task<object> ProcessRequest(JObject request)
    {
        var method = request["method"]?.Value<string>();
        var id = request["id"]?.Value<int>() ?? _nextId++;
        var @params = request["params"] as JObject;

        return method switch
        {
            "initialize" => new
            {
                jsonrpc = "2.0",
                result = new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { },
                    serverInfo = new
                    {
                        name = "SagaAudit MCP",
                        version = "1.0.0"
                    }
                },
                id
            },

            "tools/list" => new
            {
                jsonrpc = "2.0",
                result = new
                {
                    tools = GetToolDefinitions()
                },
                id
            },

            "tools/call" => await HandleToolCall(@params, id),

            _ => new
            {
                jsonrpc = "2.0",
                error = new
                {
                    code = -32601,
                    message = "Method not found"
                },
                id
            }
        };
    }

    private async Task<object> HandleToolCall(JObject? @params, int id)
    {
        var toolName = @params?["name"]?.Value<string>();
        var arguments = @params?["arguments"] as JObject;

        if (string.IsNullOrEmpty(toolName) || !_tools.TryGetValue(toolName, out var tool))
        {
            return new
            {
                jsonrpc = "2.0",
                error = new
                {
                    code = -32602,
                    message = $"Tool '{toolName}' not found"
                },
                id
            };
        }

        try
        {
            var result = await tool(arguments ?? new JObject());
            return new
            {
                jsonrpc = "2.0",
                result = new
                {
                    content = new[]
                    {
                        new
                        {
                            type = "text",
                            text = JsonConvert.SerializeObject(result, Formatting.Indented)
                        }
                    }
                },
                id
            };
        }
        catch (Exception ex)
        {
            return new
            {
                jsonrpc = "2.0",
                error = new
                {
                    code = -32603,
                    message = ex.Message
                },
                id
            };
        }
    }

    private object[] GetToolDefinitions()
    {
        return new object[]
        {
            new
            {
                name = "check_order_status",
                description = "Verifica o status de um pedido",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "check_payment_status",
                description = "Verifica o status de um pagamento",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "check_stock_reservation",
                description = "Verifica a reserva de estoque para um pedido",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "check_shipment_status",
                description = "Verifica o status do envio de um pedido",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "check_order_events",
                description = "Lista todos os eventos associados a um pedido",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "get_saga_flow_status",
                description = "Obtém o status completo do fluxo da saga para um pedido (Order → Payment → Stock → Shipping)",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        orderId = new { type = "string", description = "ID do pedido (GUID)" }
                    },
                    required = new[] { "orderId" }
                }
            },
            new
            {
                name = "list_pending_outbox_messages",
                description = "Lista mensagens pendentes no outbox de um serviço",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        service = new
                        {
                            type = "string",
                            description = "Nome do serviço: 'Order', 'Payment', 'Stock' ou 'Shipping'"
                        }
                    },
                    required = new[] { "service" }
                }
            },
            new
            {
                name = "check_processed_events",
                description = "Verifica quais eventos foram processados por um serviço",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        service = new
                        {
                            type = "string",
                            description = "Nome do serviço: 'Order', 'Payment', 'Stock' ou 'Shipping'"
                        }
                    },
                    required = new[] { "service" }
                }
            }
        };
    }

    private async Task<object> CheckOrderStatus(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var db = new DatabaseConnector("order");
        return await db.QueryAsync(
            "SELECT id, status, total_amount, created_at FROM orders WHERE id = @orderId",
            new { orderId = Guid.Parse(orderId) }
        );
    }

    private async Task<object> CheckPaymentStatus(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var db = new DatabaseConnector("payment");
        return await db.QueryAsync(
            "SELECT id, order_id, status, amount, transaction_id, created_at FROM payments WHERE order_id = @orderId",
            new { orderId = Guid.Parse(orderId) }
        );
    }

    private async Task<object> CheckStockReservation(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var db = new DatabaseConnector("stock");
        return await db.QueryAsync(
            "SELECT id, order_id, status, created_at FROM stock_reservations WHERE order_id = @orderId",
            new { orderId = Guid.Parse(orderId) }
        );
    }

    private async Task<object> CheckShipmentStatus(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var db = new DatabaseConnector("shipping");
        return await db.QueryAsync(
            "SELECT id, order_id, status, tracking_number, created_at FROM shipments WHERE order_id = @orderId",
            new { orderId = Guid.Parse(orderId) }
        );
    }

    private async Task<object> CheckOrderEvents(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var result = new
        {
            order = await CheckOrderStatus(new JObject { ["orderId"] = orderId }),
            payment = await CheckPaymentStatus(new JObject { ["orderId"] = orderId }),
            stock = await CheckStockReservation(new JObject { ["orderId"] = orderId }),
            shipment = await CheckShipmentStatus(new JObject { ["orderId"] = orderId })
        };

        return result;
    }

    private async Task<object> GetSagaFlowStatus(JObject args)
    {
        var orderId = args["orderId"]?.Value<string>();
        if (string.IsNullOrEmpty(orderId))
            throw new ArgumentException("orderId é obrigatório");

        var orderEvents = await CheckOrderEvents(new JObject { ["orderId"] = orderId });

        return new
        {
            sagaFlowAnalysis = "Fluxo da saga completo",
            events = orderEvents
        };
    }

    private async Task<object> ListPendingOutboxMessages(JObject args)
    {
        var service = args["service"]?.Value<string>()?.ToLower();
        if (string.IsNullOrEmpty(service))
            throw new ArgumentException("service é obrigatório");

        var db = new DatabaseConnector(service);
        return await db.QueryAsync(
            "SELECT id, event_id, event_type, topic, payload, created_at, published_at FROM outbox_messages WHERE published_at IS NULL ORDER BY created_at",
            null
        );
    }

    private async Task<object> CheckProcessedEvents(JObject args)
    {
        var service = args["service"]?.Value<string>()?.ToLower();
        if (string.IsNullOrEmpty(service))
            throw new ArgumentException("service é obrigatório");

        var db = new DatabaseConnector(service);
        return await db.QueryAsync(
            "SELECT event_id, event_type, processed_at FROM processed_events ORDER BY processed_at DESC LIMIT 50",
            null
        );
    }
}

public sealed class DatabaseConnector
{
    private readonly string _service;

    public DatabaseConnector(string service)
    {
        _service = service;
    }

    public async Task<object> QueryAsync(string sql, object? parameters)
    {
        var connectionString = GetConnectionString(_service);

        using var connection = new Npgsql.NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = sql;

        if (parameters != null)
        {
            foreach (var prop in parameters.GetType().GetProperties())
            {
                command.Parameters.AddWithValue($"@{prop.Name}", prop.GetValue(parameters) ?? DBNull.Value);
            }
        }

        using var reader = await command.ExecuteReaderAsync();
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(i => reader.GetName(i))
            .ToList();

        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>();
            foreach (var col in columns)
            {
                row[col] = reader[col];
            }
            rows.Add(row);
        }

        return rows;
    }

    private static string GetConnectionString(string service)
    {
        var dbName = service switch
        {
            "order" => "order_db",
            "payment" => "payment_db",
            "stock" => "stock_db",
            "shipping" => "shipping_db",
            _ => throw new ArgumentException($"Serviço desconhecido: {service}")
        };

        return $"Host=localhost;Port=5432;Database={dbName};Username=postgres;Password=postgres";
    }
}
