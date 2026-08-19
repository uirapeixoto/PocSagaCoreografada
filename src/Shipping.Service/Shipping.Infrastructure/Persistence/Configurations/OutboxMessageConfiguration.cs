using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Infrastructure.Outbox;

namespace Shipping.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.EventId).IsRequired();
        builder.Property(m => m.Topic).HasMaxLength(128).IsRequired();
        builder.Property(m => m.EventType).HasMaxLength(128).IsRequired();
        builder.Property(m => m.PartitionKey).HasMaxLength(128).IsRequired();
        builder.Property(m => m.Payload).HasColumnType("jsonb").IsRequired();
        builder.Property(m => m.CreatedAt).IsRequired();
        builder.Property(m => m.LastError).HasMaxLength(2000);

        builder.HasIndex(m => m.PublishedAt);
    }
}
