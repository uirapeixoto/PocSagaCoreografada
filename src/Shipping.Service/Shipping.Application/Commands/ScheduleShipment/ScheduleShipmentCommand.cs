using MediatR;
using Shared.Infrastructure.Behaviors;

namespace Shipping.Application.Commands.ScheduleShipment;

/// <summary>Triggered by consuming StockReserved — see docs/poc-saga-coreografada-kafka-dotnet.md §1.1.</summary>
public sealed record ScheduleShipmentCommand(
    Guid EventId,
    string EventType,
    Guid OrderId,
    string CorrelationId) : IRequest<Unit>, IEventCommand;
