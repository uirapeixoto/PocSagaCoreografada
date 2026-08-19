namespace Shared.Contracts.Common;

public static class Topics
{
    public const string OrderCreated = "order.created";
    public const string OrderCancelled = "order.cancelled";
    public const string PaymentApproved = "payment.approved";
    public const string PaymentRefunded = "payment.refunded";
    public const string PaymentFailed = "payment.failed";
    public const string StockReserved = "stock.reserved";
    public const string StockRejected = "stock.rejected";
    public const string ShipmentScheduled = "shipment.scheduled";
    public const string ShipmentFailed = "shipment.failed";

    public static readonly IReadOnlyList<string> AllEventTopics =
    [
        OrderCreated,
        OrderCancelled,
        PaymentApproved,
        PaymentRefunded,
        PaymentFailed,
        StockReserved,
        StockRejected,
        ShipmentScheduled,
        ShipmentFailed
    ];

    public static string DeadLetter(string topic) => $"{topic}.dlq";
}

public static class EventTypes
{
    public const string OrderCreated = nameof(OrderCreated);
    public const string OrderCancelled = nameof(OrderCancelled);
    public const string PaymentApproved = nameof(PaymentApproved);
    public const string PaymentRefunded = nameof(PaymentRefunded);
    public const string PaymentFailed = nameof(PaymentFailed);
    public const string StockReserved = nameof(StockReserved);
    public const string StockRejected = nameof(StockRejected);
    public const string ShipmentScheduled = nameof(ShipmentScheduled);
    public const string ShipmentFailed = nameof(ShipmentFailed);
}

public static class ServiceNames
{
    public const string Order = "order-service";
    public const string Payment = "payment-service";
    public const string Stock = "stock-service";
    public const string Shipping = "shipping-service";
    public const string SagaDashboard = "saga-dashboard";
}
