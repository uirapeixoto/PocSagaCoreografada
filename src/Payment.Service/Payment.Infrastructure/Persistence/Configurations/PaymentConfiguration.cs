using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentAggregate>
{
    public void Configure(EntityTypeBuilder<PaymentAggregate> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.PaymentId);

        builder.Property(p => p.PaymentId).ValueGeneratedNever();
        builder.Property(p => p.OrderId).IsRequired();
        builder.Property(p => p.Amount).HasColumnType("numeric(18,2)");
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.GatewayTransactionId).HasMaxLength(128);
        builder.Property(p => p.FailureReason).HasMaxLength(256);
        builder.Property(p => p.CorrelationId).HasMaxLength(128).IsRequired();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        // One payment per order — see docs/SDD.md §3.2, domain-level idempotency guard.
        builder.HasIndex(p => p.OrderId).IsUnique();
    }
}
