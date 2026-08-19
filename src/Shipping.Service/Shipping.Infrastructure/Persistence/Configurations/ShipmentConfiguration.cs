using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shipping.Domain.Aggregates;

namespace Shipping.Infrastructure.Persistence.Configurations;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("shipments");
        builder.HasKey(s => s.ShipmentId);

        builder.Property(s => s.ShipmentId).ValueGeneratedNever();
        builder.Property(s => s.OrderId).IsRequired();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(s => s.FailureReason).HasMaxLength(256);
        builder.Property(s => s.CorrelationId).HasMaxLength(128).IsRequired();
        builder.Property(s => s.CreatedAt).IsRequired();

        builder.HasIndex(s => s.OrderId).IsUnique();
    }
}
