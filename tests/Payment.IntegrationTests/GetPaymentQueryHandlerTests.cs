using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Common;
using Payment.Application.Queries.GetPayment;
using Payment.Infrastructure.Persistence;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class GetPaymentQueryHandlerTests : IClassFixture<PaymentDbContextFixture>
{
    private readonly PaymentDbContextFixture _fixture;
    private readonly IMediator _mediator;
    private readonly IPaymentRepository _repository;

    public GetPaymentQueryHandlerTests(PaymentDbContextFixture fixture)
    {
        _fixture = fixture;
        var services = new ServiceCollection();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GetPaymentQueryHandler).Assembly));
        services.AddScoped(_ => fixture.DbContext);
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        var sp = services.BuildServiceProvider();
        _mediator = sp.GetRequiredService<IMediator>();
        _repository = sp.GetRequiredService<IPaymentRepository>();
    }

    [Fact]
    public async Task Handle_WhenPaymentExists_ReturnsPaymentDetails()
    {
        var orderId = Guid.NewGuid();
        var payment = PaymentAggregate.CreatePending(orderId, 150m, "saga-correlation-1");
        payment.Approve("txn_gateway_123");

        _repository.Add(payment);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();

        var query = new GetPaymentQuery(orderId);
        var result = await _mediator.Send(query);

        result.Should().NotBeNull();
        result!.PaymentId.Should().Be(payment.PaymentId);
        result.OrderId.Should().Be(orderId);
        result.Status.Should().Be("Approved");
        result.Amount.Should().Be(150m);
        result.GatewayTransactionId.Should().Be("txn_gateway_123");
    }

    [Fact]
    public async Task Handle_WhenPaymentDoesNotExist_ReturnsNull()
    {
        var nonExistentOrderId = Guid.NewGuid();
        var query = new GetPaymentQuery(nonExistentOrderId);

        var result = await _mediator.Send(query);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithPendingPayment_ReturnsCorrectStatus()
    {
        var orderId = Guid.NewGuid();
        var payment = PaymentAggregate.CreatePending(orderId, 250m, "saga-correlation-2");

        _repository.Add(payment);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();

        var query = new GetPaymentQuery(orderId);
        var result = await _mediator.Send(query);

        result.Should().NotBeNull();
        result!.Status.Should().Be("Pending");
        result.GatewayTransactionId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithFailedPayment_ReturnsCorrectStatus()
    {
        var orderId = Guid.NewGuid();
        var payment = PaymentAggregate.CreatePending(orderId, 300m, "saga-correlation-3");
        payment.Fail("Insufficient funds");

        _repository.Add(payment);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();

        var query = new GetPaymentQuery(orderId);
        var result = await _mediator.Send(query);

        result.Should().NotBeNull();
        result!.Status.Should().Be("Failed");
        result.GatewayTransactionId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithRefundedPayment_ReturnsCorrectStatus()
    {
        var orderId = Guid.NewGuid();
        var payment = PaymentAggregate.CreatePending(orderId, 500m, "saga-correlation-4");
        payment.Approve("txn_refund_123");
        payment.Refund();

        _repository.Add(payment);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();

        var query = new GetPaymentQuery(orderId);
        var result = await _mediator.Send(query);

        result.Should().NotBeNull();
        result!.Status.Should().Be("Refunded");
        result.Amount.Should().Be(500m);
    }

    [Fact]
    public async Task Handle_WithMultiplePayments_ReturnsOnlyRequestedOne()
    {
        var orderId1 = Guid.NewGuid();
        var orderId2 = Guid.NewGuid();

        var payment1 = PaymentAggregate.CreatePending(orderId1, 100m, "saga-1");
        payment1.Approve("txn_001");

        var payment2 = PaymentAggregate.CreatePending(orderId2, 200m, "saga-2");
        payment2.Approve("txn_002");

        _repository.Add(payment1);
        _repository.Add(payment2);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _fixture.DbContext.ChangeTracker.Clear();

        var query = new GetPaymentQuery(orderId1);
        var result = await _mediator.Send(query);

        result.Should().NotBeNull();
        result!.PaymentId.Should().Be(payment1.PaymentId);
        result.OrderId.Should().Be(orderId1);
        result.Amount.Should().Be(100m);
    }
}
