using System.Text.Json;
using KafkaFlow;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shipping.Application.Commands.ScheduleShipment;

namespace Shipping.Worker.Consumers;

public sealed class StockReservedConsumer(IServiceScopeFactory scopeFactory) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<StockReservedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de StockReserved inválido.");

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new ScheduleShipmentCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            envelope.Metadata.CorrelationId));

        context.ConsumerContext.Complete();
    }
}
