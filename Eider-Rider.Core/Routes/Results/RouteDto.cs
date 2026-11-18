using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Results;

public record RouteDto
{
    public required Guid Id { get; init; }
    public required string StartAddressName { get; init; }
    public required double StartLongitude { get; init; }
    public required double StartLatitude { get; init; }
    public required string EndAddressName { get; init; }
    public required double EndLongitude { get; init; }
    public required double EndLatitude { get; init; }
    public required double Distance { get; init; }
    public DateTimeOffset DepartureTime { get; init; }
    public DateTimeOffset ArrivalTime { get; init; }
}