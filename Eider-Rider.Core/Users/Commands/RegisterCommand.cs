using System.Security.Claims;
using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Users.Commands.Abstractions;
using Eider_Rider.Core.Users.Results;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Users.Commands;

public record RegisterCommand : IRequest<RegisterCommand, Task<TokenDto>>
{
    public required string Email { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public required string PhoneNumber { get; init; }
    public required RoleNames Role { get; init; }
}

internal sealed class RegisterCommandHandler : TokenCommandHandlerBase, IRequestHandler<RegisterCommand, Task<TokenDto>>
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly RoleManager<RoleEntity> _roleManager;
    
    public RegisterCommandHandler(
        UserManager<UserEntity> userManager, RoleManager<RoleEntity> roleManager, ITokenService tokenService
        ) : base(tokenService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<TokenDto> Handle(RegisterCommand request, CancellationToken ct)
    {
        var user = new UserEntity
        {
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            UserName = request.Username
        };

        await _userManager.CreateAsync(user, request.Password);

        var role = await _roleManager.Roles
            .Where(x => x.Name == request.Role.ToString())
            .FirstAsync(ct);
        
        await _userManager.AddToRoleAsync(user, role.Name);
        var currentRoles = await _userManager.GetRolesAsync(user);

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, request.Email),
            ..currentRoles.Select(r => new Claim(ClaimTypes.Role, r))
        ];

        return await GenerateAndSaveTokensAsync(user.Id, claims);
    }
}