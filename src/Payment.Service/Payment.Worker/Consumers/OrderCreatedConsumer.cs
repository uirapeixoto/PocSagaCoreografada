using System.Text.Json;
using KafkaFlow;
using MediatR;
using Payment.Application.Commands.ApprovePayment;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Payment.Worker.Consumers;

public sealed class OrderCreatedConsumer(ISender sender) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<OrderCreatedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de OrderCreated inválido.");

        await sender.Send(new ApprovePaymentCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            envelope.Payload.TotalAmount,
            envelope.Payload.Items,
            envelope.Metadata.CorrelationId));

        context.ConsumerContext.Complete();
    }
}
