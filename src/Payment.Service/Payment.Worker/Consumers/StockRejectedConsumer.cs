using System.Text.Json;
using KafkaFlow;
using MediatR;
using Payment.Application.Commands.RefundPayment;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Payment.Worker.Consumers;

/// <summary>
/// The compensation trigger: the Payment Service alone decides to refund when it sees
/// StockRejected. See docs/poc-saga-coreografada-kafka-dotnet.md §1.2.
/// </summary>
public sealed class StockRejectedConsumer(ISender sender) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<StockRejectedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de StockRejected inválido.");

        await sender.Send(new RefundPaymentCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            TriggeredByEvent: EventTypes.StockRejected));

        context.ConsumerContext.Complete();
    }
}
