using System.Text.Json;
using KafkaFlow;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Commands.CancelOrder;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Order.Worker.Consumers;

/// <summary>
/// Reacts to ShipmentFailed by cancelling the order directly (MVP scope — see
/// docs/SDD.md §3.6 note on the possible future 2-hop compensation extension).
/// </summary>
public sealed class ShipmentFailedConsumer(IServiceScopeFactory scopeFactory) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<ShipmentFailedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de ShipmentFailed inválido.");

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new CancelOrderCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            Reason: "ShipmentFailed",
            CancelledBy: ServiceNames.Shipping));

        context.ConsumerContext.Complete();
    }
}
