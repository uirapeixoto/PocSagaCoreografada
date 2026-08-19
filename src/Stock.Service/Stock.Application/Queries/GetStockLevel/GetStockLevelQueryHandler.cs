using MediatR;
using Stock.Application.Common;

namespace Stock.Application.Queries.GetStockLevel;

public sealed class GetStockLevelQueryHandler(IStockRepository stock)
    : IRequestHandler<GetStockLevelQuery, StockLevelResult?>
{
    public async Task<StockLevelResult?> Handle(GetStockLevelQuery request, CancellationToken cancellationToken)
    {
        var level = await stock.GetStockLevelAsync(request.Sku, cancellationToken);
        return level is null ? null : new StockLevelResult(level.Sku, level.AvailableQuantity);
    }
}
