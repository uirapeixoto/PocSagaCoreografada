using MediatR;
using Payment.Application.Common;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;
using PaymentAggregate = Payment.Domain.Aggregates.Payment;

namespace Payment.Application.Commands.ApprovePayment;

public sealed class ApprovePaymentCommandHandler(
    IPaymentRepository payments,
    IPaymentGatewayClient gateway,
    IOutboxRepository outbox,
    IProcessedEventsRepository processedEvents) : IRequestHandler<ApprovePaymentCommand, Unit>
{
    public async Task<Unit> Handle(ApprovePaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = PaymentAggregate.CreatePending(request.OrderId, request.Amount, request.CorrelationId);
        var chargeResult = await gateway.ChargeAsync(request.OrderId, request.Amount, cancellationToken);

        if (chargeResult.Approved)
        {
            payment.Approve(chargeResult.TransactionId!);

            outbox.Enqueue(
                Topics.PaymentApproved,
                EventTypes.PaymentApproved,
                new PaymentApprovedPayload(payment.OrderId, payment.PaymentId, payment.Amount, chargeResult.TransactionId!, request.Items),
                request.CorrelationId,
                ServiceNames.Payment,
                partitionKey: payment.OrderId.ToString());
        }
        else
        {
            payment.Fail(chargeResult.FailureReason ?? "Falha desconhecida no gateway.");

            outbox.Enqueue(
                Topics.PaymentFailed,
                EventTypes.PaymentFailed,
                new PaymentFailedPayload(payment.OrderId, payment.PaymentId, payment.FailureReason!),
                request.CorrelationId,
                ServiceNames.Payment,
                partitionKey: payment.OrderId.ToString());
        }

        payments.Add(payment);
        await processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, cancellationToken);
        await payments.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
