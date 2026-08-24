using System.Text.Json;
using KafkaFlow;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Commands.ApprovePayment;
using Shared.Contracts.Common;
using Shared.Contracts.Events;

namespace Payment.Worker.Consumers;

public sealed class OrderCreatedConsumer(IServiceScopeFactory scopeFactory) : IMessageHandler<string>
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(IMessageContext context, string message)
    {
        var envelope = JsonSerializer.Deserialize<EventEnvelope<OrderCreatedPayload>>(message, SerializerOptions)
            ?? throw new InvalidOperationException("Payload de OrderCreated inválido.");

        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        await mediator.Send(new ApprovePaymentCommand(
            envelope.EventId,
            envelope.EventType,
            envelope.Payload.OrderId,
            envelope.Payload.TotalAmount,
            envelope.Payload.Items,
            envelope.Metadata.CorrelationId));

        context.ConsumerContext.Complete();
    }
}
