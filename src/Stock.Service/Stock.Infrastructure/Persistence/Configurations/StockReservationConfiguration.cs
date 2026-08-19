using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stock.Domain.Aggregates;

namespace Stock.Infrastructure.Persistence.Configurations;

public sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("stock_reservations");
        builder.HasKey(r => r.ReservationId);

        builder.Property(r => r.ReservationId).ValueGeneratedNever();
        builder.Property(r => r.OrderId).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.RejectionReason).HasMaxLength(256);
        builder.Property(r => r.CorrelationId).HasMaxLength(128).IsRequired();
        builder.Property(r => r.CreatedAt).IsRequired();

        builder.HasIndex(r => r.OrderId).IsUnique();

        builder.OwnsMany<ReservedItem>(r => r.Items, (Action<OwnedNavigationBuilder<StockReservation, ReservedItem>>)(items =>
        {
            items.ToTable("stock_reservation_items");
            items.WithOwner().HasForeignKey(i => i.ReservationId);
            items.HasKey(i => i.Id);
            items.Property(i => i.Sku).HasMaxLength(64).IsRequired();
            items.Property(i => i.Quantity).IsRequired();
        }));

        builder.Navigation(r => r.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
