using MediatR;

namespace Stock.Application.Commands.ReserveStock;

/// <summary>Demo-only endpoint to force a SKU to zero (or any) quantity — see docs/API-CONTRACTS.md §3.3.</summary>
public sealed record SetStockLevelCommand(string Sku, int AvailableQuantity) : IRequest<Unit>;
