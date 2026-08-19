using MediatR;

namespace Payment.Application.Queries.GetPayment;

public sealed record GetPaymentQuery(Guid OrderId) : IRequest<PaymentDetailsResult?>;

public sealed record PaymentDetailsResult(
    Guid PaymentId,
    Guid OrderId,
    string Status,
    decimal Amount,
    string? GatewayTransactionId);
