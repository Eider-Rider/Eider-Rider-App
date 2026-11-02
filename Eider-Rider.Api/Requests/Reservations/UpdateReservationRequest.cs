using Eider_Rider.Persistence.Enums;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Requests.Reservations;

public record UpdateReservationRequest
{
    public required Guid ReservationId { get; init; }
    public required double PickupLongitude { get; init; }
    public required double PickupLatitude { get; init; }
    public required double DropOffLongitude { get; init; }
    public required double DropOffLatitude { get; init; }
    public required ReservationStatus Status { get; init; }
}