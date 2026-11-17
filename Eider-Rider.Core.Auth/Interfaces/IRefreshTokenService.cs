namespace Eider_Rider.Core.Auth.Interfaces;

public interface IRefreshTokenService
{
    Task<Guid?> GetUserIdForValidRefreshTokenAsync(string refreshToken);
}