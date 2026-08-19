using Shared.Contracts.Common;
using Shared.Infrastructure.Behaviors;
using Shared.Messaging.Configuration;
using Stock.Application.Commands.ReserveStock;
using Stock.Infrastructure;
using Stock.Worker.Consumers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ReserveStockCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
});

builder.Services.AddStockInfrastructure(builder.Configuration);
builder.Services.AddOutboxPublisher(builder.Configuration);

builder.Services.AddSagaKafka(builder.Configuration,
[
    new KafkaConsumerRegistration(Topics.PaymentApproved, typeof(PaymentApprovedConsumer))
]);

var host = builder.Build();
host.Run();
