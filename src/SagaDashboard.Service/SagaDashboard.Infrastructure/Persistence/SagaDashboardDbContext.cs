using Microsoft.EntityFrameworkCore;

namespace SagaDashboard.Infrastructure.Persistence;

public sealed class SagaDashboardDbContext(DbContextOptions<SagaDashboardDbContext> options) : DbContext(options)
{
    public DbSet<SagaStatusProjection> SagaStatuses => Set<SagaStatusProjection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SagaDashboardDbContext).Assembly);
    }
}
