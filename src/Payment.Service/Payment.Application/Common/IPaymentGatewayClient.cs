namespace Payment.Application.Common;

public sealed record GatewayChargeResult(bool Approved, string? TransactionId, string? FailureReason);

/// <summary>
/// Simulated payment gateway for the POC (see docs/TASKS.md Fase 2). A real
/// integration would sit behind this same interface; retries are handled by the
/// caller via Polly (docs/SDD.md §6).
/// </summary>
public interface IPaymentGatewayClient
{
    Task<GatewayChargeResult> ChargeAsync(Guid orderId, decimal amount, CancellationToken ct);

    Task RefundAsync(string gatewayTransactionId, decimal amount, CancellationToken ct);
}
