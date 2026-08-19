using MediatR;
using Shared.Infrastructure.Behaviors;

namespace Payment.Application.Commands.RefundPayment;

/// <summary>
/// Triggered by consuming StockRejected. No orchestrator tells the Payment Service to
/// refund — it simply owns this subscription and decides on its own to compensate.
/// See docs/poc-saga-coreografada-kafka-dotnet.md §1.2.
/// </summary>
public sealed record RefundPaymentCommand(
    Guid EventId,
    string EventType,
    Guid OrderId,
    string TriggeredByEvent) : IRequest<Unit>, IEventCommand;
