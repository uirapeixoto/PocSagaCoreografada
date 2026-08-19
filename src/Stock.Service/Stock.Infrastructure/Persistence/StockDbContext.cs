using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Stock.Domain.Aggregates;

namespace Stock.Infrastructure.Persistence;

public sealed class StockDbContext(DbContextOptions<StockDbContext> options) : DbContext(options)
{
    public DbSet<StockReservation> Reservations => Set<StockReservation>();
    public DbSet<StockLevel> StockLevels => Set<StockLevel>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StockDbContext).Assembly);
    }
}
