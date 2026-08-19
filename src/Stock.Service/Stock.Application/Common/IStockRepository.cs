using Stock.Domain.Aggregates;

namespace Stock.Application.Common;

public interface IStockRepository
{
    void AddReservation(StockReservation reservation);

    Task<StockReservation?> GetReservationByOrderIdAsync(Guid orderId, CancellationToken ct);

    Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct);

    Task<IReadOnlyDictionary<string, StockLevel>> GetStockLevelsAsync(IEnumerable<string> skus, CancellationToken ct);

    void AddStockLevel(StockLevel level);

    Task SaveChangesAsync(CancellationToken ct);
}
