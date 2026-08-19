using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Common;
using Order.Infrastructure.Idempotency;
using Order.Infrastructure.Outbox;
using Order.Infrastructure.Persistence;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;

namespace Order.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Persistence-only registrations, shared by both Order.Api (reads + command intake)
    /// and Order.Worker (event consumers + outbox publisher). Kafka wiring and the
    /// background OutboxPublisherService are registered separately by each host — see
    /// Order.Worker's Program.cs — since only one process per DB should run the publisher.
    /// </summary>
    public static IServiceCollection AddOrderInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrderDb")
            ?? throw new InvalidOperationException("Connection string 'OrderDb' não configurada.");

        services.AddDbContext<OrderDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IOrderRepository, OrderRepository>();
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
