using Microsoft.EntityFrameworkCore;
using Shipping.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Shipping.IntegrationTests;

public sealed class ShippingDbContextFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("shipping_db_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public ShippingDbContext DbContext { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<ShippingDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        DbContext = new ShippingDbContext(options);
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _container.DisposeAsync();
    }
}
