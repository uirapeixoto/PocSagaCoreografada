using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.Infrastructure.Outbox;

/// <summary>
/// Poll-based background publisher: reads pending rows from the outbox table and
/// publishes them to Kafka, marking each as published only after a successful send.
/// Failures are left in place for the next poll (idempotent to retry).
/// </summary>
public sealed class OutboxPublisherService(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxPublisherOptions> options,
    ILogger<OutboxPublisherService> logger) : BackgroundService
{
    private readonly OutboxPublisherOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.PollingInterval);

        do
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha ao processar outbox_messages pendentes.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishPendingAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        var pending = await repository.GetPendingAsync(_options.BatchSize, ct);

        foreach (var message in pending)
        {
            try
            {
                await publisher.PublishAsync(message.Topic, message.PartitionKey, message.Payload, ct);
                await repository.MarkAsPublishedAsync(message.Id, ct);

                logger.LogInformation(
                    "Evento {EventType} ({EventId}) publicado no tópico {Topic}.",
                    message.EventType, message.EventId, message.Topic);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await repository.MarkAsFailedAsync(message.Id, ex.Message, ct);
                logger.LogWarning(
                    ex,
                    "Falha ao publicar evento {EventType} ({EventId}) no tópico {Topic}. Será retentado.",
                    message.EventType, message.EventId, message.Topic);
            }
        }
    }
}
