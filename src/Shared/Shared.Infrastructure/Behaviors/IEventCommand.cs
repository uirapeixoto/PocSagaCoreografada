namespace Shared.Infrastructure.Behaviors;

/// <summary>
/// Marker interface for MediatR commands originated from a consumed Kafka event.
/// Carries the event identity needed by <see cref="IdempotencyBehavior{TRequest,TResponse}"/>.
/// </summary>
public interface IEventCommand
{
    Guid EventId { get; }
    string EventType { get; }
}
