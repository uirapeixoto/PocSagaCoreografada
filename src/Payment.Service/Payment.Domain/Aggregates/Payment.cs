using Payment.Domain.Enums;

namespace Payment.Domain.Aggregates;

/// <summary>
/// Payment aggregate — one per order (unique OrderId, see docs/SDD.md §3.2). This
/// uniqueness is the domain-level idempotency guard, complementing processed_events.
/// </summary>
public sealed class Payment
{
    public Guid PaymentId { get; private init; }
    public Guid OrderId { get; private init; }
    public decimal Amount { get; private init; }
    public PaymentStatus Status { get; private set; }
    public string? GatewayTransactionId { get; private set; }
    public string? FailureReason { get; private set; }
    public string CorrelationId { get; private init; } = default!;
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Payment() { }

    public static Payment CreatePending(Guid orderId, decimal amount, string correlationId) =>
        new()
        {
            PaymentId = Guid.NewGuid(),
            OrderId = orderId,
            Amount = amount,
            Status = PaymentStatus.Pending,
            CorrelationId = correlationId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    public void Approve(string gatewayTransactionId)
    {
        Status = PaymentStatus.Approved;
        GatewayTransactionId = gatewayTransactionId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Fail(string reason)
    {
        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Refund()
    {
        if (Status != PaymentStatus.Approved)
            throw new InvalidOperationException($"Não é possível estornar um pagamento com status {Status}.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
