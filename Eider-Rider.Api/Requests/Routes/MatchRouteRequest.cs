using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Requests.Routes;

public record MatchRouteRequest
{
    public required double StartLongitude { get; init; }
    public required double StartLatitude { get; init; }
    public required double EndLongitude { get; init; }
    public required double EndLatitude { get; init; }
    public required double SearchRadiusMeters { get; init; }
    public required DateTimeOffset ArrivalTime { get; init; }
}