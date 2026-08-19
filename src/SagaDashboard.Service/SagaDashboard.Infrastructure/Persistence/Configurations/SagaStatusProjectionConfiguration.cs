using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SagaDashboard.Infrastructure.Persistence.Configurations;

public sealed class SagaStatusProjectionConfiguration : IEntityTypeConfiguration<SagaStatusProjection>
{
    public void Configure(EntityTypeBuilder<SagaStatusProjection> builder)
    {
        builder.ToTable("saga_status");
        builder.HasKey(s => s.CorrelationId);

        builder.Property(s => s.CorrelationId).HasMaxLength(128);
        builder.Property(s => s.OrderId).IsRequired();
        builder.Property(s => s.CurrentStep).HasMaxLength(64).IsRequired();
        builder.Property(s => s.Status).HasMaxLength(32).IsRequired();
        builder.Property(s => s.EventsTimelineJson).HasColumnName("events_timeline").HasColumnType("jsonb");
        builder.Property(s => s.UpdatedAt).IsRequired();

        builder.HasIndex(s => s.OrderId);
    }
}
