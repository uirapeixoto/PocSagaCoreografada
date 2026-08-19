using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.Application.Common;

public interface IPaymentRepository
{
    void Add(PaymentAggregate payment);

    Task<PaymentAggregate?> GetByOrderIdAsync(Guid orderId, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
