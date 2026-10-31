using System.Net;
using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Users.Commands.Abstractions;
using Eider_Rider.Core.Users.Results;

namespace Eider_Rider.Core.Users.Commands;

public record RefreshTokenCommand : IRequest<RefreshTokenCommand, Task<TokenDto>>
{
    public required string RefreshToken { get; init; }
}

internal sealed class RefreshTokenCommandHandler : TokenCommandHandlerBase, IRequestHandler<RefreshTokenCommand, Task<TokenDto>>
{
    private readonly IRefreshTokenService _refreshTokenService;
    IAuthorizedUserProvider _authorizedUserProvider;
    
    public RefreshTokenCommandHandler(ITokenService tokenService, IAuthorizedUserProvider authorizedUserProvider, IRefreshTokenService refreshTokenService) : base(tokenService)
    {
        _authorizedUserProvider = authorizedUserProvider;
        _refreshTokenService = refreshTokenService;
    }

    public async Task<TokenDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = _authorizedUserProvider.GetCurrentUserId();
        var isTokenValid = await _refreshTokenService.ValidateRefreshTokenAsync(userId, request.RefreshToken);
        if (!isTokenValid)
        {
            throw new InvalidTokenException("Invalid refresh token", HttpStatusCode.BadRequest);
        }

        var currentUserClaims = _authorizedUserProvider.GetCurrentUserClaims();
        
        return await GenerateAndSaveTokensAsync(userId, currentUserClaims);
    }
}