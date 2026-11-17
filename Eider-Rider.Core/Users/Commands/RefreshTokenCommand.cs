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

public record RefreshTokenCommand : IRequest<RefreshTokenCommand, Task<TokenDto>>
{
    public required string RefreshToken { get; init; }
}

internal sealed class RefreshTokenCommandHandler : TokenCommandHandlerBase, IRequestHandler<RefreshTokenCommand, Task<TokenDto>>
{
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly UserManager<UserEntity> _userManager;
    
    public RefreshTokenCommandHandler(ITokenService tokenService, UserManager<UserEntity> userManager, IRefreshTokenService refreshTokenService) : base(tokenService)
    {
        _userManager = userManager;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<TokenDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = await _refreshTokenService.GetUserIdForValidRefreshTokenAsync(request.RefreshToken);
        if (userId is null)
        {
            throw new InvalidTokenException("Invalid refresh token", HttpStatusCode.BadRequest);
        }

        var user = await _userManager.FindByIdAsync(userId.Value.ToString());
        if (user is null)
        {
            throw new InvalidTokenException("Invalid refresh token", HttpStatusCode.BadRequest);
        }

        var roles = await _userManager.GetRolesAsync(user);
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            .. roles.Select(role => new Claim(ClaimTypes.Role, role))
        ];
        
        return await GenerateAndSaveTokensAsync(user.Id, claims);
    }
}