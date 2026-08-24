using System.Text.Json;
using System.Text.Json.Serialization;
using Newtonsoft.Json.Linq;
using Npgsql;

namespace SagaAudit.Mcp;

public static class CheckOrderTool
{
    public static async Task Main(string[] args)
    {
        var orderId = args.Length > 0 ? args[0] : "bbdddcc2-fe69-4b83-a72b-adbadeba3429";

        Console.WriteLine("════════════════════════════════════════════════════════════");
        Console.WriteLine($"Verificando Status do Pedido: {orderId}");
        Console.WriteLine("════════════════════════════════════════════════════════════");
        Console.WriteLine();

        // Order Service
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("📦 ORDER SERVICE");
        Console.ResetColor();
        var orderData = await QueryDatabase("order_db", $"SELECT id, status, total_amount, created_at FROM orders WHERE id = '{orderId}'");
        PrintResults(orderData);
        Console.WriteLine();

        // Payment Service
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("💳 PAYMENT SERVICE");
        Console.ResetColor();
        var paymentData = await QueryDatabase("payment_db", $"SELECT id, order_id, status, amount, transaction_id, created_at FROM payments WHERE order_id = '{orderId}'");
        PrintResults(paymentData);
        Console.WriteLine();

        // Stock Service
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("📊 STOCK SERVICE");
        Console.ResetColor();
        var stockData = await QueryDatabase("stock_db", $"SELECT id, order_id, status, created_at FROM stock_reservations WHERE order_id = '{orderId}'");
        PrintResults(stockData);
        Console.WriteLine();

        // Shipping Service
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("🚚 SHIPPING SERVICE");
        Console.ResetColor();
        var shippingData = await QueryDatabase("shipping_db", $"SELECT id, order_id, status, tracking_number, created_at FROM shipments WHERE order_id = '{orderId}'");
        PrintResults(shippingData);
        Console.WriteLine();

        // Análise
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("════════════════════════════════════════════════════════════");
        Console.WriteLine("ANÁLISE DO FLUXO DA SAGA");
        Console.WriteLine("════════════════════════════════════════════════════════════");
        Console.ResetColor();

        Console.WriteLine($"Order    : {(orderData.Count > 0 ? "✅ OK" : "❌ Faltando")}");
        Console.WriteLine($"Payment  : {(paymentData.Count > 0 ? "✅ OK" : "❌ Faltando")}");
        Console.WriteLine($"Stock    : {(stockData.Count > 0 ? "✅ OK" : "❌ Faltando")}");
        Console.WriteLine($"Shipping : {(shippingData.Count > 0 ? "✅ OK" : "❌ Faltando")}");
        Console.WriteLine();
    }

    static async Task<List<Dictionary<string, object?>>> QueryDatabase(string database, string query)
    {
        var connectionString = $"Host=localhost;Port=5432;Database={database};Username=postgres;Password=postgres";
        var results = new List<Dictionary<string, object?>>();

        try
        {
            using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            using var cmd = connection.CreateCommand();
            cmd.CommandText = query;

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[reader.GetName(i)] = reader.GetValue(i);
                }
                results.Add(row);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"❌ Erro ao conectar: {ex.Message}");
            Console.ResetColor();
        }

        return results;
    }

    static void PrintResults(List<Dictionary<string, object?>> results)
    {
        if (results.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ Nenhum registro encontrado");
            Console.ResetColor();
            return;
        }

        var headers = results[0].Keys.ToList();

        // Header
        foreach (var header in headers)
        {
            Console.Write(header.PadRight(30));
        }
        Console.WriteLine();
        Console.WriteLine(new string('─', headers.Count * 30));

        // Rows
        foreach (var row in results)
        {
            foreach (var header in headers)
            {
                var value = row[header]?.ToString() ?? "NULL";
                Console.Write(value.PadRight(30));
            }
            Console.WriteLine();
        }
    }
}
