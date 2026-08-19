using SagaDashboard.Infrastructure;
using SagaDashboard.Worker.Consumers;
using Shared.Contracts.Common;
using Shared.Messaging.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSagaDashboardInfrastructure(builder.Configuration);

builder.Services.AddSagaKafka(builder.Configuration,
    Topics.AllEventTopics
        .Select(topic => new KafkaConsumerRegistration(topic, typeof(SagaEventProjectionConsumer)))
        .ToList());

var host = builder.Build();
host.Run();
