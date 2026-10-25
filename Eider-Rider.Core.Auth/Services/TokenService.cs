using System.Security.Claims;
using Eider_Rider.Core.Auth.Interfaces;

namespace Eider_Rider.Core.Auth.Services;

public class TokenService : ITokenService
{
    public Task<string> GenerateAccessToken(IEnumerable<Claim> claims)
    {
        throw new NotImplementedException();
    }

    public Task<(string, DateTime)> GenerateRefreshToken()
    {
        throw new NotImplementedException();
    }
}