namespace Stock.Domain.Aggregates;

/// <summary>
/// Simplified stock ledger for the POC (docs/SDD.md §3.3). Seeded with at least one
/// SKU at zero quantity so the compensation demo can force a StockRejected.
/// </summary>
public sealed class StockLevel
{
    public string Sku { get; private init; } = default!;
    public int AvailableQuantity { get; private set; }

    private StockLevel() { }

    public static StockLevel Create(string sku, int availableQuantity) =>
        new() { Sku = sku, AvailableQuantity = availableQuantity };

    public bool TryReserve(int quantity)
    {
        if (AvailableQuantity < quantity)
            return false;

        AvailableQuantity -= quantity;
        return true;
    }

    public void SetAvailableQuantity(int quantity) => AvailableQuantity = quantity;
}
