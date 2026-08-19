using KafkaFlow;

namespace Shared.Messaging.Configuration;

/// <summary>
/// Describes one consumer group subscription: a topic plus the typed MediatR-facing
/// handler that will process each deserialized <c>EventEnvelope&lt;TPayload&gt;</c>.
/// </summary>
public sealed record KafkaConsumerRegistration(string Topic, Type HandlerType);
