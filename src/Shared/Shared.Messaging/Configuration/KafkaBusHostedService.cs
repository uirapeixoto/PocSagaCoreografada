using KafkaFlow;
using Microsoft.Extensions.Hosting;

namespace Shared.Messaging.Configuration;

/// <summary>
/// Starts/stops the KafkaFlow bus alongside the host lifetime. IKafkaBus is created
/// once via IServiceProvider.CreateKafkaBus() and driven entirely through Start/StopAsync
/// — there is no separate consumer loop to manage.
/// </summary>
public sealed class KafkaBusHostedService(IServiceProvider serviceProvider) : IHostedService
{
    private IKafkaBus? _bus;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _bus = serviceProvider.CreateKafkaBus();
        return _bus.StartAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) =>
        _bus?.StopAsync() ?? Task.CompletedTask;
}
