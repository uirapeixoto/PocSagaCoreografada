using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Behaviors;
using Shipping.Api.Endpoints;
using Shipping.Application.Commands.ScheduleShipment;
using Shipping.Infrastructure;
using Shipping.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ScheduleShipmentCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

builder.Services.AddShippingInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<ShippingDbContext>().Database.MigrateAsync();
}

app.MapShipmentEndpoints();

app.Run();
