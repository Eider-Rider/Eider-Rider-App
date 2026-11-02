using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Requests.Reservations;

public record CreateReservationRequest
{
    public required double PickupLongitude { get; init; }
    public required double PickupLatitude { get; init; }
    public required double DropOffLongitude { get; init; }
    public required double DropOffLatitude { get; init; }
    public required Guid RouteId { get; init; }
}