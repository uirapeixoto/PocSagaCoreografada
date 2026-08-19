using FluentAssertions;
using NSubstitute;
using Shared.Contracts.Common;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using Stock.Application.Commands.ReserveStock;
using Stock.Application.Common;
using Stock.Domain.Aggregates;

namespace Stock.UnitTests;

public class ReserveStockCommandHandlerTests
{
    [Fact]
    public async Task Handle_publishes_StockReserved_when_all_items_available()
    {
        var stock = Substitute.For<IStockRepository>();
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        stock.GetStockLevelsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, StockLevel> { ["SKU-001"] = StockLevel.Create("SKU-001", 10) });

        var handler = new ReserveStockCommandHandler(stock, outbox, processedEvents);
        var command = new ReserveStockCommand(
            Guid.NewGuid(), "PaymentApproved", Guid.NewGuid(),
            [new ReserveStockItem("SKU-001", 2)], "saga-1");

        await handler.Handle(command, CancellationToken.None);

        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Topics.StockReserved));
    }

    [Fact]
    public async Task Handle_publishes_StockRejected_when_quantity_insufficient()
    {
        var stock = Substitute.For<IStockRepository>();
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        stock.GetStockLevelsAsync(Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, StockLevel> { ["SKU-OUT-OF-STOCK"] = StockLevel.Create("SKU-OUT-OF-STOCK", 0) });

        var handler = new ReserveStockCommandHandler(stock, outbox, processedEvents);
        var command = new ReserveStockCommand(
            Guid.NewGuid(), "PaymentApproved", Guid.NewGuid(),
            [new ReserveStockItem("SKU-OUT-OF-STOCK", 1)], "saga-1");

        await handler.Handle(command, CancellationToken.None);

        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Topics.StockRejected));
    }
}
