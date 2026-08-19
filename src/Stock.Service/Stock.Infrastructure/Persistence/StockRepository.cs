using Microsoft.EntityFrameworkCore;
using Stock.Application.Common;
using Stock.Domain.Aggregates;

namespace Stock.Infrastructure.Persistence;

public sealed class StockRepository(StockDbContext dbContext) : IStockRepository
{
    public void AddReservation(StockReservation reservation) => dbContext.Reservations.Add(reservation);

    public Task<StockReservation?> GetReservationByOrderIdAsync(Guid orderId, CancellationToken ct) =>
        dbContext.Reservations.Include(r => r.Items).FirstOrDefaultAsync(r => r.OrderId == orderId, ct);

    public Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct) =>
        dbContext.StockLevels.FirstOrDefaultAsync(s => s.Sku == sku, ct);

    public async Task<IReadOnlyDictionary<string, StockLevel>> GetStockLevelsAsync(IEnumerable<string> skus, CancellationToken ct)
    {
        var skuList = skus.Distinct().ToList();
        var levels = await dbContext.StockLevels.Where(s => skuList.Contains(s.Sku)).ToListAsync(ct);
        return levels.ToDictionary(s => s.Sku);
    }

    public void AddStockLevel(StockLevel level) => dbContext.StockLevels.Add(level);

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);
}
