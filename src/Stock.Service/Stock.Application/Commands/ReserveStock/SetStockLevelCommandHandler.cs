using MediatR;
using Stock.Application.Common;
using Stock.Domain.Aggregates;

namespace Stock.Application.Commands.ReserveStock;

public sealed class SetStockLevelCommandHandler(IStockRepository stock) : IRequestHandler<SetStockLevelCommand, Unit>
{
    public async Task<Unit> Handle(SetStockLevelCommand request, CancellationToken cancellationToken)
    {
        var level = await stock.GetStockLevelAsync(request.Sku, cancellationToken);

        if (level is null)
            stock.AddStockLevel(StockLevel.Create(request.Sku, request.AvailableQuantity));
        else
            level.SetAvailableQuantity(request.AvailableQuantity);

        await stock.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
