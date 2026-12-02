using DispatchR;
using Eider_Rider.Api.Requests.Routes;
using Eider_Rider.Core.Cars.Queries;
using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Core.Routes.Commands;
using Eider_Rider.Core.Routes.Queries;
using Eider_Rider.Core.Routes.Results;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Controllers;

public static class RouteController
{
    public static IEndpointRouteBuilder MapRoutes(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/routes");

        group.WithTags("Routes");

        group.MapPost("/create", CreateRouteAsync)
            .RequireAuthorization(PolicyNames.Driver);
        group.MapPost("/match", GetMatchedRouteAsync)
            .RequireAuthorization(PolicyNames.Passenger);

        group.MapGet("/", GetMyRoutesAsync)
            .RequireAuthorization(PolicyNames.Driver);
        group.MapGet("/path", GetRoutePathAsync)
            .RequireAuthorization(PolicyNames.Driver);
        
        group.MapDelete("/cancel/{routeId}", CancelRouteAsync)
            .RequireAuthorization(PolicyNames.Driver);
        
        return endpoints;
    }

    private static async Task<Results<NoContent, NotFound>> CancelRouteAsync([FromServices] IMediator mediator,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, [FromRoute] Guid routeId, CancellationToken ct)
    {
        var deleted = await mediator.Send(new DeleteRouteByIdCommand
        {
            RouteId = routeId,
            DriverId = authorizedUserProvider.GetCurrentUserId()
        }, ct);

        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<RouteDto>, NoContent>> GetMatchedRouteAsync([FromBody] MatchRouteRequest request, 
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var route = await mediator.Send(new GetMatchedRouteQuery
        {
            Start = geometryFactory.CreatePoint(new Coordinate(request.StartLongitude, request.StartLatitude)),
            End = geometryFactory.CreatePoint(new Coordinate(request.EndLongitude, request.EndLatitude)),
            SearchRadiusMeters = request.SearchRadiusMeters,
            ArrivalTime = request.ArrivalTime
        }, ct);

        if (route is null)
        {
            return TypedResults.NoContent();
        }

        return TypedResults.Ok(route);
    }

    private static async Task<Ok<Guid>> CreateRouteAsync([FromBody] CreateRouteRequest request,
        [FromServices] IMediator mediator, [FromServices] IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var driverId = authorizedUserProvider.GetCurrentUserId();
        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        
        var result = await mediator.Send(new CreateRouteCommand
        {
            DriverId = driverId,
            StartAddressName = request.StartAddressName,
            Start = geometryFactory.CreatePoint(new Coordinate(request.StartLongitude, request.StartLatitude)),
            EndAddressName = request.EndAddressName,
            End = geometryFactory.CreatePoint(new Coordinate(request.EndLongitude, request.EndLatitude)),
            DepartureTime = request.DepartureTime,
            ArrivalTime = request.ArrivalTime
        }, ct);

        return TypedResults.Ok(result);
    }
    
    private static async Task<Ok<IEnumerable<RouteDto>>> GetMyRoutesAsync([FromServices] IMediator mediator,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var driverId = authorizedUserProvider.GetCurrentUserId();

        var routes = await mediator.Send(new GetAllRoutesByUserIdQuery
        {
            DriverId = driverId
        }, ct);

        return TypedResults.Ok(routes);
    }
    
    private static async Task<Results<Ok<double[][]>, NotFound>> GetRoutePathAsync(
        [FromHeader] Guid routeId, [FromServices] IMediator mediator,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var path = await mediator.Send(new GetRoutePathQuery
        {
            RouteId = routeId,
            DriverId = authorizedUserProvider.GetCurrentUserId()
        }, ct);

        return path is null ? TypedResults.NotFound() : TypedResults.Ok(path);
    }
}