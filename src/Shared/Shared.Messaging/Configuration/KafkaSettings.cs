namespace Shared.Messaging.Configuration;

public sealed class KafkaSettings
{
    public const string SectionName = "Kafka";

    public required string BootstrapServers { get; init; }
    public required string ConsumerGroupId { get; init; }
    public required string SourceService { get; init; }
}
