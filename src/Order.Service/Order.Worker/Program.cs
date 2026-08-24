using Order.Application.Commands.CreateOrder;
using Order.Infrastructure;
using Order.Worker.Consumers;
using Shared.Contracts.Common;
using Shared.Infrastructure.Behaviors;
using Shared.Messaging.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
});

builder.Services.AddOrderInfrastructure(builder.Configuration);
builder.Services.AddOutboxPublisher(builder.Configuration);

builder.Services.AddSagaKafka(builder.Configuration,
[
    new KafkaConsumerRegistration(Topics.PaymentFailed, typeof(PaymentFailedConsumer)),
    new KafkaConsumerRegistration(Topics.PaymentRefunded, typeof(PaymentRefundedConsumer)),
    new KafkaConsumerRegistration(Topics.ShipmentFailed, typeof(ShipmentFailedConsumer))
]);

var host = builder.Build();
host.Run();
