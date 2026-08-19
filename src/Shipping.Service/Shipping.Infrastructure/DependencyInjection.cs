using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Shipping.Application.Common;
using Shipping.Infrastructure.Idempotency;
using Shipping.Infrastructure.Outbox;
using Shipping.Infrastructure.Persistence;

namespace Shipping.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddShippingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ShippingDb")
            ?? throw new InvalidOperationException("Connection string 'ShippingDb' não configurada.");

        services.AddDbContext<ShippingDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IShipmentRepository, ShipmentRepository>();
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
