using Microsoft.EntityFrameworkCore;
using Order.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Order.IntegrationTests;

/// <summary>
/// Spins up a real Postgres via Testcontainers so EF Core mappings (including the
/// owned OrderItem collection, see docs/SDD.md §3.1) are validated against a real
/// database rather than an in-memory provider. Requires Docker to be running.
/// </summary>
public sealed class OrderDbContextFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("order_db_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public OrderDbContext DbContext { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        DbContext = new OrderDbContext(options);
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _container.DisposeAsync();
    }
}
