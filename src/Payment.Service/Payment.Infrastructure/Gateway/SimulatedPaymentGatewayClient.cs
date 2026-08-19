using Microsoft.Extensions.Logging;
using Payment.Application.Common;
using Polly;
using Polly.Retry;

namespace Payment.Infrastructure.Gateway;

/// <summary>
/// Deterministic fake gateway for the POC: approves any order under
/// <see cref="RejectionThreshold"/>, rejects the rest (so demos can force a decline
/// without external dependencies). Wrapped with Polly retry for transient failures,
/// per docs/SDD.md §6.
/// </summary>
public sealed class SimulatedPaymentGatewayClient(ILogger<SimulatedPaymentGatewayClient> logger) : IPaymentGatewayClient
{
    private const decimal RejectionThreshold = 100_000m;

    private static readonly ResiliencePipeline RetryPipeline = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            Delay = TimeSpan.FromMilliseconds(200)
        })
        .Build();

    public async Task<GatewayChargeResult> ChargeAsync(Guid orderId, decimal amount, CancellationToken ct)
    {
        return await RetryPipeline.ExecuteAsync(async _ =>
        {
            await Task.Delay(50, ct);

            if (amount >= RejectionThreshold)
            {
                logger.LogWarning("Gateway recusou cobrança do pedido {OrderId}: valor {Amount} acima do limite.", orderId, amount);
                return new GatewayChargeResult(false, null, "InsufficientFunds");
            }

            var transactionId = $"txn_{Guid.NewGuid():N}";
            logger.LogInformation("Gateway aprovou cobrança do pedido {OrderId}: {TransactionId}.", orderId, transactionId);
            return new GatewayChargeResult(true, transactionId, null);
        }, ct);
    }

    public async Task RefundAsync(string gatewayTransactionId, decimal amount, CancellationToken ct)
    {
        await RetryPipeline.ExecuteAsync(async _ =>
        {
            await Task.Delay(50, ct);
            logger.LogInformation("Gateway estornou transação {TransactionId} no valor de {Amount}.", gatewayTransactionId, amount);
        }, ct);
    }
}
