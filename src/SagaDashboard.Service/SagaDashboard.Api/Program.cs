using Microsoft.EntityFrameworkCore;
using SagaDashboard.Api.Endpoints;
using SagaDashboard.Infrastructure;
using SagaDashboard.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSagaDashboardInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<SagaDashboardDbContext>().Database.MigrateAsync();
}

app.MapSagaEndpoints();

app.Run();
