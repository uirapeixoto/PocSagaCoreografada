using Microsoft.EntityFrameworkCore;
using Payment.Api.Endpoints;
using Payment.Application.Commands.ApprovePayment;
using Payment.Infrastructure;
using Payment.Infrastructure.Persistence;
using Shared.Infrastructure.Behaviors;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ApprovePaymentCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
});

builder.Services.AddPaymentInfrastructure(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<PaymentDbContext>().Database.MigrateAsync();
}

app.MapPaymentEndpoints();

app.Run();
