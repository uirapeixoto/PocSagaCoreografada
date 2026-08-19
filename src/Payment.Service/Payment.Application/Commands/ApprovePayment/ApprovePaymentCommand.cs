using MediatR;
using Shared.Contracts.Events;
using Shared.Infrastructure.Behaviors;

namespace Payment.Application.Commands.ApprovePayment;

/// <summary>Triggered by consuming OrderCreated — see docs/poc-saga-coreografada-kafka-dotnet.md §1.1.</summary>
public sealed record ApprovePaymentCommand(
    Guid EventId,
    string EventType,
    Guid OrderId,
    decimal Amount,
    IReadOnlyList<OrderItemPayload> Items,
    string CorrelationId) : IRequest<Unit>, IEventCommand;
