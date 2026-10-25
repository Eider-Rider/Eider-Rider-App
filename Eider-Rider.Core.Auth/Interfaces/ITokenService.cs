using System.Security.Claims;

namespace Eider_Rider.Core.Auth.Interfaces;

public interface ITokenService
{
    Task<string> GenerateAccessToken(IEnumerable<Claim> claims);
    Task<(string, DateTime)> GenerateRefreshToken();
}