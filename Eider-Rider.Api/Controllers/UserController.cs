using DispatchR;
using Eider_Rider.Api.Requests.Users;
using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Core.Users.Commands;
using Eider_Rider.Core.Users.Queries;
using Eider_Rider.Core.Users.Results;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using LoginRequest = Eider_Rider.Api.Requests.Users.LoginRequest;
using RegisterRequest = Eider_Rider.Api.Requests.Users.RegisterRequest;

namespace Eider_Rider.Api.Controllers;

public static class UserController
{
    public static IEndpointRouteBuilder MapUsers(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/users");

        group.WithTags("Users");

        group.MapPost("/login", LoginAsync);
        group.MapPost("/register/user", RegisterAsPassengerAsync);
        group.MapPost("/register/driver", RegisterAsDriverAsync);

        group.MapPost("/token/refresh", RefreshTokenAsync);

        group.MapGet("/", GetUserByIdAsync)
            .RequireAuthorization(PolicyNames.Authenticated);
        
        return endpoints;
    }

    private static async Task<Ok<TokenDto>> LoginAsync([FromBody] LoginRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new LoginCommand
        {
            Email = request.Email,
            Password = request.Password,
        }, ct);
        
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<TokenDto>> RegisterAsPassengerAsync([FromBody] RegisterRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var results = await mediator.Send(new RegisterCommand
        {
            Email = request.Email,
            Password = request.Password,
            Username = request.Username,
            PhoneNumber = request.PhoneNumber,
            Role = RoleNames.Passenger
        }, ct);
        
        return TypedResults.Ok(results);
    }
    
    private static async Task<Ok<TokenDto>> RegisterAsDriverAsync([FromBody] RegisterRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var results = await mediator.Send(new RegisterCommand
        {
            Email = request.Email,
            Password = request.Password,
            Username = request.Username,
            PhoneNumber = request.PhoneNumber,
            Role = RoleNames.Driver
        }, ct);
        
        return TypedResults.Ok(results);
    }

    private static async Task<Ok<TokenDto>> RefreshTokenAsync([FromBody] RefreshTokenRequest request,
        [FromServices] IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new RefreshTokenCommand
        {
            RefreshToken =  request.RefreshToken
        }, ct);
        
        return TypedResults.Ok(result);
    }

    private static async Task<Ok<UserDto>> GetUserByIdAsync([FromServices] IMediator mediator,
        [FromServices] IAuthorizedUserProvider authorizedUserProvider, CancellationToken ct)
    {
        var userId = authorizedUserProvider.GetCurrentUserId();

        var user = await mediator.Send(new GetUserByIdQuery
        {
            UserId = userId
        }, ct);
        
        return TypedResults.Ok(user);
    }
}