using Confluent.Kafka;
using KafkaFlow;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Outbox;
using Shared.Messaging.Producing;

namespace Shared.Messaging.Configuration;

public static class KafkaFlowServiceCollectionExtensions
{
    /// <summary>
    /// Registers the KafkaFlow cluster for a service: one producer (used exclusively by
    /// the Outbox publisher, see Shared.Infrastructure.Outbox.OutboxPublisherService) and
    /// one consumer per subscribed topic, each routed to its own typed handler.
    /// Producer/consumer tuning mirrors docs/poc-saga-coreografada-kafka-dotnet.md §5:
    /// idempotent producer with acks=all, manual offset commit per consumer.
    /// </summary>
    public static IServiceCollection AddSagaKafka(
        this IServiceCollection services,
        IConfiguration configuration,
        IReadOnlyList<KafkaConsumerRegistration> consumers)
    {
        var settings = configuration.GetSection(KafkaSettings.SectionName).Get<KafkaSettings>()
            ?? throw new InvalidOperationException($"Configuration section '{KafkaSettings.SectionName}' is missing.");

        services.AddSingleton(settings);
        services.AddSingleton<IEventPublisher, KafkaFlowEventPublisher>();
        services.AddHostedService<KafkaBusHostedService>();

        services.AddKafka(kafka =>
        {
            kafka.UseMicrosoftLog();

            kafka.AddCluster(cluster =>
            {
                cluster.WithBrokers([settings.BootstrapServers]);

                cluster.AddProducer(
                    KafkaFlowEventPublisher.ProducerName,
                    producer => producer
                        .DefaultTopic(consumers.Count > 0 ? consumers[0].Topic : string.Empty)
                        .AddMiddlewares(m => m.AddSerializer<RawJsonSerializer>())
                        .WithAcks(KafkaFlow.Acks.All)
                        .WithProducerConfig(new ProducerConfig
                        {
                            EnableIdempotence = true,
                            MessageSendMaxRetries = int.MaxValue,
                            MaxInFlight = 5,
                            LingerMs = 5,
                            CompressionType = CompressionType.Snappy
                        }));

                foreach (var consumer in consumers)
                {
                    cluster.AddConsumer(c => c
                        .Topic(consumer.Topic)
                        .WithGroupId(settings.ConsumerGroupId)
                        .WithName($"{settings.ConsumerGroupId}-{consumer.Topic}")
                        .WithAutoOffsetReset(KafkaFlow.AutoOffsetReset.Earliest)
                        .WithMaxPollIntervalMs(300_000)
                        .WithWorkersCount(1)
                        .WithBufferSize(10)
                        .WithManualMessageCompletion()
                        .WithConsumerConfig(new ConsumerConfig
                        {
                            EnableAutoCommit = false,
                            IsolationLevel = IsolationLevel.ReadCommitted
                        })
                        .AddMiddlewares(m => m
                            .AddDeserializer<RawJsonSerializer>()
                            .AddTypedHandlers(h => h.AddHandlers([consumer.HandlerType]))));
                }
            });
        });

        return services;
    }
}
