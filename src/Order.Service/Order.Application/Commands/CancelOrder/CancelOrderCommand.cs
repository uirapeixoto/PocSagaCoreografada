using MediatR;
using Shared.Infrastructure.Behaviors;

namespace Order.Application.Commands.CancelOrder;

/// <summary>
/// Triggered by consuming PaymentRefunded or ShipmentFailed — see the compensation
/// flow in docs/poc-saga-coreografada-kafka-dotnet.md §1.2.
/// </summary>
public sealed record CancelOrderCommand(
    Guid EventId,
    string EventType,
    Guid OrderId,
    string Reason,
    string CancelledBy) : IRequest<Unit>, IEventCommand;
