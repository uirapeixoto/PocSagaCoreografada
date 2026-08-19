using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Stock.Application.Common;
using Stock.Infrastructure.Idempotency;
using Stock.Infrastructure.Outbox;
using Stock.Infrastructure.Persistence;

namespace Stock.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddStockInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StockDb")
            ?? throw new InvalidOperationException("Connection string 'StockDb' não configurada.");

        services.AddDbContext<StockDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IOutboxRepository, EfOutboxRepository>();
        services.AddScoped<IProcessedEventsRepository, EfProcessedEventsRepository>();

        return services;
    }

    public static IServiceCollection AddOutboxPublisher(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxPublisherOptions>(configuration.GetSection("OutboxPublisher"));
        services.AddHostedService<OutboxPublisherService>();
        return services;
    }
}
