using MediatR;

namespace Shipping.Application.Queries.GetShipment;

public sealed record GetShipmentQuery(Guid OrderId) : IRequest<ShipmentDetailsResult?>;

public sealed record ShipmentDetailsResult(
    Guid ShipmentId,
    Guid OrderId,
    string Status,
    DateOnly? EstimatedDeliveryDate,
    string? FailureReason);
