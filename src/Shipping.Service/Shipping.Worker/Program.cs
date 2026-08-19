using Shared.Contracts.Common;
using Shared.Infrastructure.Behaviors;
using Shared.Messaging.Configuration;
using Shipping.Application.Commands.ScheduleShipment;
using Shipping.Infrastructure;
using Shipping.Worker.Consumers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ScheduleShipmentCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
});

builder.Services.AddShippingInfrastructure(builder.Configuration);
builder.Services.AddOutboxPublisher(builder.Configuration);

builder.Services.AddSagaKafka(builder.Configuration,
[
    new KafkaConsumerRegistration(Topics.StockReserved, typeof(StockReservedConsumer))
]);

var host = builder.Build();
host.Run();
