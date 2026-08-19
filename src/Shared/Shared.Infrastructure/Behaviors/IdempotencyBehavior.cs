using MediatR;
using Microsoft.Extensions.Logging;
using Shared.Infrastructure.Idempotency;

namespace Shared.Infrastructure.Behaviors;

/// <summary>
/// Last barrier before the domain handler runs: short-circuits if the event's EventId
/// was already processed, so at-least-once redelivery from Kafka never duplicates a
/// side effect. See docs/poc-saga-coreografada-kafka-dotnet.md §6.
/// </summary>
public sealed class IdempotencyBehavior<TRequest, TResponse>(
    IProcessedEventsRepository processedEvents,
    ILogger<IdempotencyBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IEventCommand
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (await processedEvents.ExistsAsync(request.EventId, cancellationToken))
        {
            logger.LogWarning(
                "Evento {EventType} ({EventId}) já processado, ignorando reentrega.",
                request.EventType, request.EventId);
            return default!;
        }

        return await next();
    }
}
