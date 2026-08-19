using MediatR;

namespace Stock.Application.Queries.GetStockLevel;

public sealed record GetStockLevelQuery(string Sku) : IRequest<StockLevelResult?>;

public sealed record StockLevelResult(string Sku, int AvailableQuantity);
