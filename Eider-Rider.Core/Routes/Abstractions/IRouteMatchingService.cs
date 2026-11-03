using Eider_Rider.Core.Routes.Queries;
using Eider_Rider.Core.Routes.Results;

namespace Eider_Rider.Core.Routes.Abstractions;

public interface IRouteMatchingService
{
    Task<RouteDto?> MatchRoute(GetMatchedRouteQuery query, CancellationToken ct);
}