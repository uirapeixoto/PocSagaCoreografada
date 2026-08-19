using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Infrastructure.Idempotency;

namespace Shipping.Infrastructure.Persistence.Configurations;

public sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("processed_events");
        builder.HasKey(e => e.EventId);

        builder.Property(e => e.EventType).HasMaxLength(128).IsRequired();
        builder.Property(e => e.ProcessedAt).IsRequired();
    }
}
