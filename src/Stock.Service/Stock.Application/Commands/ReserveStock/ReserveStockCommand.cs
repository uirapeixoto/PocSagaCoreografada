using MediatR;
using Shared.Infrastructure.Behaviors;

namespace Stock.Application.Commands.ReserveStock;

/// <summary>Triggered by consuming PaymentApproved — see docs/poc-saga-coreografada-kafka-dotnet.md §1.1.</summary>
public sealed record ReserveStockCommand(
    Guid EventId,
    string EventType,
    Guid OrderId,
    IReadOnlyList<ReserveStockItem> Items,
    string CorrelationId) : IRequest<Unit>, IEventCommand;

public sealed record ReserveStockItem(string Sku, int Quantity);
