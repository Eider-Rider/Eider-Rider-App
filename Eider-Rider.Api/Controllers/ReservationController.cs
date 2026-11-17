using DispatchR;
using Eider_Rider.Api.Requests.Reservations;
using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Core.Reservations.Commands;
using Eider_Rider.Core.Reservations.Queries;
using Eider_Rider.Core.Reservations.Results;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Api.Controllers;

public static class ReservationController
{
    public static IEndpointRouteBuilder MapReservations(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/reservations");
        
        group.WithTags("Reservations");

        group.MapGet("/get/{routeId:Guid}", GetReservationByRouteIdAsync)
            .RequireAuthorization(PolicyNames.Driver);
        group.MapGet("/mine", GetMyReservationsAsync)
            .RequireAuthorization(PolicyNames.Passenger);

        group.MapPost("/create", CreateReservationAsync)
            .RequireAuthorization(PolicyNames.Passenger);
        group.MapPost("/update", UpdateReservationAsync)
            .RequireAuthorization(PolicyNames.Passenger, PolicyNames.Driver);
        
        group.MapDelete("/delete/{reservationId:Guid}", DeleteReservationAsync)
            .RequireAuthorization(PolicyNames.Passenger, PolicyNames.Admin);
        
        return endpoints;
    }
    
    private static async Task<Ok<IEnumerable<ReservationDto>>> GetReservationByRouteIdAsync([FromRoute] Guid routeId,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetReservationsByRouteIdQuery
        {
            RouteId = routeId
        }, ct);
        
        return TypedResults.Ok(result);
    }
    
    private static async Task<Ok<IEnumerable<ReservationDto>>> GetMyReservationsAsync(
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, [FromServices] IMediator mediator, 
        CancellationToken ct)
    {
        var passengerId = authorizedUserProvider.GetCurrentUserId();
        
        var result = await mediator.Send(new GetReservationsByUserIdQuery
        {
            PassengerId = passengerId
        }, ct);
        
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<Guid>> CreateReservationAsync([FromBody] CreateReservationRequest request,
        [FromServices] IMediator mediator, IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var userId = authorizedUserProvider.GetCurrentUserId();
        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

        var result = await mediator.Send(new CreateReservationCommand
        {
            PickupPoint = geometryFactory.CreatePoint(new Coordinate(request.PickupLongitude, request.PickupLatitude)),
            DropOffPoint = geometryFactory.CreatePoint(new Coordinate(request.DropOffLongitude, request.DropOffLatitude)),
            PassengerId = userId,
            RouteId = request.RouteId
        }, ct);
        
        return TypedResults.Ok(result);
    }

    private static async Task<NoContent> UpdateReservationAsync([FromBody] UpdateReservationRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        await mediator.Send(new UpdateReservationCommand
        {
            ReservationId = request.ReservationId,
            Status = request.Status,
            PickupPoint = new Point(request.PickupLongitude, request.PickupLatitude),
            DropOffPoint = new Point(request.DropOffLongitude, request.DropOffLatitude)
        }, ct);
        
        return TypedResults.NoContent();
    }
    
    private static async Task<NoContent> DeleteReservationAsync([FromRoute] Guid reservationId,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        await mediator.Send(new DeleteReservationByIdCommand
        {
            ReservationId = reservationId
        }, ct);
        
        return TypedResults.NoContent();
    }
}