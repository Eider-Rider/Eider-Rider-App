using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Routes.Abstractions;
using Eider_Rider.Core.Routes.Results;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Queries;

public record GetMatchedRouteQuery : IRequest<GetMatchedRouteQuery, Task<RouteDto?>>
{
    public required Point Start { get; init; }
    public required Point End { get; init; }
    public required double SearchRadiusMeters { get; init; }
    public required DateTimeOffset ArrivalTime { get; init; }
}

internal class GetMatchedRouteQueryHandler : IRequestHandler<GetMatchedRouteQuery, Task<RouteDto?>>
{
    private readonly IRouteMatchingService _routeMatchingService;

    public GetMatchedRouteQueryHandler(IRouteMatchingService routeMatchingService)
    {
        _routeMatchingService = routeMatchingService;
    }

    public async Task<RouteDto?> Handle(GetMatchedRouteQuery request, CancellationToken ct)
    {
        return await _routeMatchingService.MatchRoute(request, ct);
    }

}