using MediatR;
using Payment.Application.Common;

namespace Payment.Application.Queries.GetPayment;

public sealed class GetPaymentQueryHandler(IPaymentRepository payments)
    : IRequestHandler<GetPaymentQuery, PaymentDetailsResult?>
{
    public async Task<PaymentDetailsResult?> Handle(GetPaymentQuery request, CancellationToken cancellationToken)
    {
        var payment = await payments.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (payment is null)
            return null;

        return new PaymentDetailsResult(
            payment.PaymentId,
            payment.OrderId,
            payment.Status.ToString(),
            payment.Amount,
            payment.GatewayTransactionId);
    }
}
