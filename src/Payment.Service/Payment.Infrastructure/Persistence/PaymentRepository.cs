using Microsoft.EntityFrameworkCore;
using Payment.Application.Common;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.Infrastructure.Persistence;

public sealed class PaymentRepository(PaymentDbContext dbContext) : IPaymentRepository
{
    public void Add(PaymentAggregate payment) => dbContext.Payments.Add(payment);

    public Task<PaymentAggregate?> GetByOrderIdAsync(Guid orderId, CancellationToken ct) =>
        dbContext.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId, ct);

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);
}
