using FluentAssertions;
using Payment.Domain.Enums;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.UnitTests;

public class PaymentAggregateTests
{
    [Fact]
    public void CreatePending_starts_as_pending()
    {
        var payment = PaymentAggregate.CreatePending(Guid.NewGuid(), 100m, "saga-1");

        payment.Status.Should().Be(PaymentStatus.Pending);
    }

    [Fact]
    public void Approve_sets_status_and_transaction_id()
    {
        var payment = PaymentAggregate.CreatePending(Guid.NewGuid(), 100m, "saga-1");

        payment.Approve("txn_123");

        payment.Status.Should().Be(PaymentStatus.Approved);
        payment.GatewayTransactionId.Should().Be("txn_123");
    }

    [Fact]
    public void Refund_throws_when_payment_was_not_approved()
    {
        var payment = PaymentAggregate.CreatePending(Guid.NewGuid(), 100m, "saga-1");

        var act = payment.Refund;

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Refund_moves_approved_payment_to_refunded()
    {
        var payment = PaymentAggregate.CreatePending(Guid.NewGuid(), 100m, "saga-1");
        payment.Approve("txn_123");

        payment.Refund();

        payment.Status.Should().Be(PaymentStatus.Refunded);
    }
}
