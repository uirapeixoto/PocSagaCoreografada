using Microsoft.EntityFrameworkCore;
using Stock.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Stock.IntegrationTests;

public sealed class StockDbContextFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("stock_db_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public StockDbContext DbContext { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<StockDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        DbContext = new StockDbContext(options);
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _container.DisposeAsync();
    }
}
