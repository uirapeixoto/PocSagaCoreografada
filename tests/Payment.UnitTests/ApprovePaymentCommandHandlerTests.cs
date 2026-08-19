using FluentAssertions;
using NSubstitute;
using Payment.Application.Commands.ApprovePayment;
using Payment.Application.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;

namespace Payment.UnitTests;

public class ApprovePaymentCommandHandlerTests
{
    private static ApprovePaymentCommand BuildCommand() => new(
        Guid.NewGuid(),
        "OrderCreated",
        Guid.NewGuid(),
        100m,
        [new OrderItemPayload("SKU-001", 1, 100m)],
        "saga-1");

    [Fact]
    public async Task Handle_publishes_PaymentApproved_when_gateway_approves()
    {
        var payments = Substitute.For<IPaymentRepository>();
        var gateway = Substitute.For<IPaymentGatewayClient>();
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        gateway.ChargeAsync(Arg.Any<Guid>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>())
            .Returns(new GatewayChargeResult(true, "txn_123", null));

        var handler = new ApprovePaymentCommandHandler(payments, gateway, outbox, processedEvents);

        await handler.Handle(BuildCommand(), CancellationToken.None);

        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Shared.Contracts.Common.Topics.PaymentApproved));
        payments.Received(1).Add(Arg.Any<Payment.Domain.Aggregates.Payment>());
    }

    [Fact]
    public async Task Handle_publishes_PaymentFailed_when_gateway_rejects()
    {
        var payments = Substitute.For<IPaymentRepository>();
        var gateway = Substitute.For<IPaymentGatewayClient>();
        var outbox = Substitute.For<IOutboxRepository>();
        var processedEvents = Substitute.For<IProcessedEventsRepository>();

        gateway.ChargeAsync(Arg.Any<Guid>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>())
            .Returns(new GatewayChargeResult(false, null, "InsufficientFunds"));

        var handler = new ApprovePaymentCommandHandler(payments, gateway, outbox, processedEvents);

        await handler.Handle(BuildCommand(), CancellationToken.None);

        outbox.Received(1).Add(Arg.Is<OutboxMessage>(m => m.Topic == Shared.Contracts.Common.Topics.PaymentFailed));
    }
}
