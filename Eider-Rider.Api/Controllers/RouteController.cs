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

        group.MapGet("/", GetMyRoutesAsync)
            .RequireAuthorization(PolicyNames.Driver);
        
        return endpoints;
    }

    private static async Task<Ok<Guid>> CreateRouteAsync([FromBody] CreateRouteRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateRouteCommand
        {
            DriverId = request.DriverId,
            StartAddressName = request.StartAddressName,
            Start = new Point(request.StartLongitude, request.StartLatitude),
            EndAddressName = request.EndAddressName,
            End = new Point(request.EndLongitude, request.EndLatitude)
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
}