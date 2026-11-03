using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Routes.Results;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Queries;

public record GetMatchedRouteQuery : IRequest<GetMatchedRouteQuery, Task<RouteDto>>
{
    public required Point Start { get; init; }
    public required Point End { get; init; }
    public required double DistanceFromStartPoint { get; init; }
}

internal class GetMatchedRouteQueryHandler : IRequestHandler<GetMatchedRouteQuery, Task<RouteDto>>
{
    
    
    public Task<RouteDto> Handle(GetMatchedRouteQuery request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}