using Microsoft.EntityFrameworkCore;
using Payment.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Payment.IntegrationTests;

public sealed class PaymentDbContextFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("payment_db_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public PaymentDbContext DbContext { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options;

        DbContext = new PaymentDbContext(options);
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _container.DisposeAsync();
    }
}
