using Microsoft.EntityFrameworkCore;
using Order.Api.Endpoints;
using Order.Application.Commands.CreateOrder;
using Order.Infrastructure;
using Order.Infrastructure.Persistence;
using Shared.Infrastructure.Behaviors;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

builder.Services.AddOrderInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.MigrateAsync();
}

app.MapOrderEndpoints();

app.Run();
