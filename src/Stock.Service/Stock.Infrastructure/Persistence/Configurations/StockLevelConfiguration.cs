using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stock.Domain.Aggregates;

namespace Stock.Infrastructure.Persistence.Configurations;

public sealed class StockLevelConfiguration : IEntityTypeConfiguration<StockLevel>
{
    public void Configure(EntityTypeBuilder<StockLevel> builder)
    {
        builder.ToTable("stock_levels");
        builder.HasKey(s => s.Sku);

        builder.Property(s => s.Sku).HasMaxLength(64);
        builder.Property(s => s.AvailableQuantity).IsRequired();

        // Seed: SKU-001 has stock for the happy-path demo; SKU-OUT-OF-STOCK is zeroed
        // so Demo 2 (compensation) can be triggered without extra setup — see
        // docs/TASKS.md Fase 3 and docs/poc-saga-coreografada-kafka-dotnet.md §11.
        builder.HasData(
            StockLevel.Create("SKU-001", 100),
            StockLevel.Create("SKU-002", 50),
            StockLevel.Create("SKU-OUT-OF-STOCK", 0));
    }
}
