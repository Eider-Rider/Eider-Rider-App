using Eider_Rider.Core.Routes.Abstractions;
using Eider_Rider.Core.Routes.Queries;
using Eider_Rider.Core.Routes.Results;

namespace Eider_Rider.Core.Routes.Services;

public class RouteMatchingService : IRouteMatchingService
{
    public async Task<RouteDto?> MatchRoute(GetMatchedRouteQuery query, CancellationToken ct)
    {
        await Task.Delay(1, ct);
        return null;
    }
}