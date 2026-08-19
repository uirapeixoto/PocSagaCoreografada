using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Common;
using Payment.Infrastructure.Gateway;
using Payment.Infrastructure.Idempotency;
using Payment.Infrastructure.Outbox;
using Payment.Infrastructure.Persistence;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;

namespace Payment.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PaymentDb")
            ?? throw new InvalidOperationException("Connection string 'PaymentDb' não configurada.");

        services.AddDbContext<PaymentDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IOutboxRepository, EfOutboxRepository>();
        services.AddScoped<IProcessedEventsRepository, EfProcessedEventsRepository>();
        services.AddSingleton<IPaymentGatewayClient, SimulatedPaymentGatewayClient>();

        return services;
    }

    public static IServiceCollection AddOutboxPublisher(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxPublisherOptions>(configuration.GetSection("OutboxPublisher"));
        services.AddHostedService<OutboxPublisherService>();
        return services;
    }
}
