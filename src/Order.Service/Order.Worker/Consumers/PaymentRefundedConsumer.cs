using System.Text.Json;
using KafkaFlow;
using MediatR;
using Order.Application.Commands.CancelOrder;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Order.Worker.Consumers;

/// <summary>
/// Reacts to PaymentRefunded (compensation trigger) by cancelling the order — see
/// docs/poc-saga-coreografada-kafka-dotnet.md §1.2. No orchestrator decided this;
/// the Order Service simply owns the subscription to this event.
/// </summary>
public sealed class PaymentRefundedConsumer(ISender sender) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<PaymentRefundedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de PaymentRefunded inválido.");

        await sender.Send(new CancelOrderCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            Reason: "PaymentRefunded",
            CancelledBy: ServiceNames.Payment));

        context.ConsumerContext.Complete();
    }
}
