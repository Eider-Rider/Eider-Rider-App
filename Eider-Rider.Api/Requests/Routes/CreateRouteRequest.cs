using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Requests.Routes;

public record CreateRouteRequest
{
    public required string StartAddressName { get; init; }
    public required double StartLongitude { get; init; }
    public required double StartLatitude { get; init; }
    public required string EndAddressName { get; init; }
    public required double EndLongitude { get; init; }
    public required double EndLatitude { get; init; }
    public required DateTimeOffset DepartureTime { get; init; }
    public required DateTimeOffset ArrivalTime { get; init; }
}