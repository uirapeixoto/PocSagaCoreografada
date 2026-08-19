using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Stock.Application.Common;
using Stock.Domain.Aggregates;

namespace Stock.Application.Commands.ReserveStock;

public sealed class ReserveStockCommandHandler(
    IStockRepository stock,
    IOutboxRepository outbox,
    IProcessedEventsRepository processedEvents) : IRequestHandler<ReserveStockCommand, Unit>
{
    public async Task<Unit> Handle(ReserveStockCommand request, CancellationToken cancellationToken)
    {
        var skus = request.Items.Select(i => i.Sku);
        var levels = await stock.GetStockLevelsAsync(skus, cancellationToken);

        var unavailable = request.Items
            .Where(i => !levels.TryGetValue(i.Sku, out var level) || level.AvailableQuantity < i.Quantity)
            .Select(i => i.Sku)
            .ToList();

        if (unavailable.Count > 0)
        {
            var rejection = StockReservation.CreateRejected(request.OrderId, "InsufficientStock", request.CorrelationId);
            stock.AddReservation(rejection);

            outbox.Enqueue(
                Topics.StockRejected,
                EventTypes.StockRejected,
                new StockRejectedPayload(request.OrderId, "InsufficientStock", unavailable),
                request.CorrelationId,
                ServiceNames.Stock,
                partitionKey: request.OrderId.ToString());
        }
        else
        {
            foreach (var item in request.Items)
                levels[item.Sku].TryReserve(item.Quantity);

            var reservation = StockReservation.CreateReserved(
                request.OrderId,
                request.Items.Select(i => (i.Sku, i.Quantity)).ToList(),
                request.CorrelationId);

            stock.AddReservation(reservation);

            outbox.Enqueue(
                Topics.StockReserved,
                EventTypes.StockReserved,
                new StockReservedPayload(
                    request.OrderId,
                    reservation.ReservationId,
                    reservation.Items.Select(i => new ReservedItemPayload(i.Sku, i.Quantity)).ToList()),
                request.CorrelationId,
                ServiceNames.Stock,
                partitionKey: request.OrderId.ToString());
        }

        await processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, cancellationToken);
        await stock.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
