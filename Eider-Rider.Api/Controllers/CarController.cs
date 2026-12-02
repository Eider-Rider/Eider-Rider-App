using DispatchR;
using Eider_Rider.Api.Requests.Cars;
using Eider_Rider.Core.Cars.Commands;
using Eider_Rider.Core.Cars.Queries;
using Eider_Rider.Core.Cars.Results;
using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Eider_Rider.Api.Controllers;

public static class CarController
{
    public static IEndpointRouteBuilder MapCars(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/car");

        group.WithTags("Cars");

        group.MapPost("/create", CreateCarAsync)
            .RequireAuthorization(PolicyNames.Driver);
        
        group.MapPut("/update", UpdateCarAsync)
            .RequireAuthorization(PolicyNames.Driver);

        group.MapGet("/", GetMyCarAsync)
            .RequireAuthorization(PolicyNames.Driver);
        
        return endpoints;
    }

    private static async Task<Results<Ok<CarDto>, NotFound>> GetMyCarAsync([FromServices] IMediator mediator,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var driverId = authorizedUserProvider.GetCurrentUserId();

        var car = await mediator.Send(new GetCarByUserIdQuery
        {
            DriverId = driverId,
        }, ct);

        return car is null ? TypedResults.NotFound() : TypedResults.Ok(car);
    }

    private static async Task<Ok<Guid>> CreateCarAsync([FromBody] CreateCarRequest request, 
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, [FromServices] IMediator mediator, 
        CancellationToken ct)
    {
        var driverId = authorizedUserProvider.GetCurrentUserId();
        
        var carId = await mediator.Send(new CreateCarCommand
        {
            UserId = driverId,
            Name = request.Name,
            RegistrationNumber = request.RegistrationNumber,
            FuelConsumption = request.FuelConsumption,
            Seats = request.Seats,
        }, ct);
        
        return TypedResults.Ok(carId);
    }

    private static async Task<NoContent> UpdateCarAsync([FromBody] UpdateCarRequest request,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, [FromServices] IMediator mediator, 
        CancellationToken ct)
    {
        var driverId = authorizedUserProvider.GetCurrentUserId();
        
        await mediator.Send(new UpdateCarCommand
        {
            DriverId = driverId,
            Name = request.Name,
            RegistrationNumber = request.RegistrationNumber,
            FuelConsumption = request.FuelConsumption,
            Seats = request.Seats,
        }, ct);
        
        return TypedResults.NoContent();
    }
}