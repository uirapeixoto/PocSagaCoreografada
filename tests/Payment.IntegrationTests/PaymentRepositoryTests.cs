using FluentAssertions;
using Payment.Infrastructure.Persistence;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class PaymentRepositoryTests : IClassFixture<PaymentDbContextFixture>
{
    private readonly PaymentDbContextFixture _fixture;

    public PaymentRepositoryTests(PaymentDbContextFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Payment_round_trips_through_postgres()
    {
        var repository = new PaymentRepository(_fixture.DbContext);
        var orderId = Guid.NewGuid();
        var payment = PaymentAggregate.CreatePending(orderId, 100m, "saga-1");
        payment.Approve("txn_123");

        repository.Add(payment);
        await repository.SaveChangesAsync(CancellationToken.None);

        _fixture.DbContext.ChangeTracker.Clear();

        var reloaded = await repository.GetByOrderIdAsync(orderId, CancellationToken.None);

        reloaded.Should().NotBeNull();
        reloaded!.GatewayTransactionId.Should().Be("txn_123");
    }
}
