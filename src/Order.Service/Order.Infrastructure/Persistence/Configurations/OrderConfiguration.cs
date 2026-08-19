using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Order.Domain.Aggregates;

namespace Order.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order.Domain.Aggregates.Order>
{
    public void Configure(EntityTypeBuilder<Order.Domain.Aggregates.Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.OrderId);

        builder.Property(o => o.OrderId).ValueGeneratedNever();
        builder.Property(o => o.CustomerId).IsRequired();
        builder.Property(o => o.TotalAmount).HasColumnType("numeric(18,2)");
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(o => o.CorrelationId).HasMaxLength(128).IsRequired();
        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.UpdatedAt).IsRequired();

        builder.HasIndex(o => o.CorrelationId);

        builder.OwnsMany<OrderItem>(o => o.Items, (Action<OwnedNavigationBuilder<Order.Domain.Aggregates.Order, OrderItem>>)(items =>
        {
            items.ToTable("order_items");
            items.WithOwner().HasForeignKey(i => i.OrderId);
            items.HasKey(i => i.Id);
            items.Property(i => i.Sku).HasMaxLength(64).IsRequired();
            items.Property(i => i.Quantity).IsRequired();
            items.Property(i => i.Price).HasColumnType("numeric(18,2)");
        }));

        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
