using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaDashboard.Infrastructure.Persistence;

namespace SagaDashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSagaDashboardInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SagaDashboardDb")
            ?? throw new InvalidOperationException("Connection string 'SagaDashboardDb' não configurada.");

        services.AddDbContext<SagaDashboardDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<SagaProjectionRepository>();

        return services;
    }
}
