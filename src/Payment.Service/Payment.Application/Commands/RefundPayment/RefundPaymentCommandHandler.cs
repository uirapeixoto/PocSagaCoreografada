using MediatR;
using Payment.Application.Common;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.Idempotency;
using Shared.Infrastructure.Outbox;

namespace Payment.Application.Commands.RefundPayment;

public sealed class RefundPaymentCommandHandler(
    IPaymentRepository payments,
    IPaymentGatewayClient gateway,
    IOutboxRepository outbox,
    IProcessedEventsRepository processedEvents) : IRequestHandler<RefundPaymentCommand, Unit>
{
    public async Task<Unit> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await payments.GetByOrderIdAsync(request.OrderId, cancellationToken)
            ?? throw new InvalidOperationException($"Pagamento do pedido {request.OrderId} não encontrado para estorno.");

        await gateway.RefundAsync(payment.GatewayTransactionId!, payment.Amount, cancellationToken);
        payment.Refund();

        outbox.Enqueue(
            Topics.PaymentRefunded,
            EventTypes.PaymentRefunded,
            new PaymentRefundedPayload(payment.OrderId, payment.PaymentId, payment.Amount, request.TriggeredByEvent),
            payment.CorrelationId,
            ServiceNames.Payment,
            partitionKey: payment.OrderId.ToString());

        await processedEvents.MarkAsProcessedAsync(request.EventId, request.EventType, cancellationToken);
        await payments.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
