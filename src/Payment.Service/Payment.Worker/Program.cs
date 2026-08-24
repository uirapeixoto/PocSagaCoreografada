using Payment.Application.Commands.ApprovePayment;
using Payment.Infrastructure;
using Payment.Worker.Consumers;
using Shared.Contracts.Common;
using Shared.Infrastructure.Behaviors;
using Shared.Messaging.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(ApprovePaymentCommand).Assembly);
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
    cfg.AddOpenBehavior(typeof(IdempotencyBehavior<,>));
});

builder.Services.AddPaymentInfrastructure(builder.Configuration);
builder.Services.AddOutboxPublisher(builder.Configuration);

builder.Services.AddSagaKafka(builder.Configuration,
[
    new KafkaConsumerRegistration(Topics.OrderCreated, typeof(OrderCreatedConsumer)),
    new KafkaConsumerRegistration(Topics.StockRejected, typeof(StockRejectedConsumer))
]);



var host = builder.Build();
host.Run();
