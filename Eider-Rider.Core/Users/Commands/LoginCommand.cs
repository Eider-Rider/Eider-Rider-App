using System.Net;
using System.Security.Claims;
using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Users.Commands.Abstractions;
using Eider_Rider.Core.Users.Results;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace Eider_Rider.Core.Users.Commands;

public record LoginCommand : IRequest<LoginCommand, Task<TokenDto>>
{
    public required string Email { get; init; }
    public required  string Password { get; init; }
}

internal sealed class LoginCommandHandler : TokenCommandHandlerBase, IRequestHandler<LoginCommand, Task<TokenDto>>
{
    private readonly SignInManager<UserEntity> _signInManager;
    private readonly UserManager<UserEntity> _userManager;
    
    public LoginCommandHandler(ITokenService tokenService, UserManager<UserEntity> userManager, SignInManager<UserEntity> signInManager) : base(tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<TokenDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            throw new EntityNotFoundException("User not found", HttpStatusCode.NotFound);
        }

        var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);

        if (!isPasswordValid)
        {
            throw new UnauthorizedAccessException("Invalid password");
        }
        
        var currentRoles = await _userManager.GetRolesAsync(user);

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, request.Email),
            .. currentRoles.Select(r => new Claim(ClaimTypes.Role, r))
        ];
        
        return await GenerateAndSaveTokensAsync(user.Id, claims);
    }
}