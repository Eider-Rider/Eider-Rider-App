using Eider_Rider.Persistence.Enums;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Reservations.Results;

public class ReservationDto
{
    public required Guid ReservationId { get; init; }
    public required ReservationStatus Status { get; init; }
    public required double PickupLongitude { get; init; }
    public required double PickupLatitude { get; init; }
    public required double DropOffLongitude { get; init; }
    public required double DropOffLatitude { get; init; }
}