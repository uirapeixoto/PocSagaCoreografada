using System.Text.Json;
using KafkaFlow;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Order.Application.Commands.CancelOrder;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Order.Worker.Consumers;

/// <summary>
/// Reacts to PaymentFailed by cancelling the order directly — a rejected charge never
/// reaches StockRejected/PaymentRefunded, so without this subscription the order would
/// stay stuck in "Created" forever. See docs/poc-saga-coreografada-kafka-dotnet.md §1
/// (tabela) and docs/RUNBOOK-caminho-feliz.md §4.2.
/// </summary>
public sealed class PaymentFailedConsumer(IServiceScopeFactory scopeFactory) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<PaymentFailedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de PaymentFailed inválido.");

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new CancelOrderCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            Reason: "PaymentFailed",
            CancelledBy: ServiceNames.Payment));

        context.ConsumerContext.Complete();
    }
}
