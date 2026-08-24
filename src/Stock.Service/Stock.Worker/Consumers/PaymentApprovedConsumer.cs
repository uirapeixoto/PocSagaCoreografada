using System.Text.Json;
using KafkaFlow;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Stock.Application.Commands.ReserveStock;

namespace Stock.Worker.Consumers;

public sealed class PaymentApprovedConsumer(IServiceScopeFactory scopeFactory) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<PaymentApprovedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de PaymentApproved inválido.");

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new ReserveStockCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            envelope.Payload.Items.Select(i => new ReserveStockItem(i.Sku, i.Quantity)).ToList(),
            envelope.Metadata.CorrelationId));

        context.ConsumerContext.Complete();
    }
}
