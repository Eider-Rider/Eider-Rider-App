using System.Security.Claims;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Users.Results;

namespace Eider_Rider.Core.Users.Commands.Abstractions;

internal abstract class TokenCommandHandlerBase
{
    private readonly ITokenService _tokenService;

    protected TokenCommandHandlerBase(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }
    
    protected async Task<TokenDto> GenerateAndSaveTokensAsync(Guid userId, IEnumerable<Claim> claims)
    {
        var accessToken = await _tokenService.GenerateAccessToken(claims);
        var (refreshToken, expirationDate) = await _tokenService.GenerateRefreshToken();
        
        await _tokenService.SaveRefreshTokenAsync(refreshToken, userId, expirationDate);

        return new TokenDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };
    }
}