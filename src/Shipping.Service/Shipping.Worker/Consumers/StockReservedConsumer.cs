using System.Text.Json;
using KafkaFlow;
using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shipping.Application.Commands.ScheduleShipment;

namespace Shipping.Worker.Consumers;

public sealed class StockReservedConsumer(ISender sender) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<StockReservedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de StockReserved inválido.");

        await sender.Send(new ScheduleShipmentCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            envelope.Metadata.CorrelationId));

        context.ConsumerContext.Complete();
    }
}
