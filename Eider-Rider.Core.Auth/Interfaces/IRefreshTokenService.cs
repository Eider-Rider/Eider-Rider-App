namespace Eider_Rider.Core.Auth.Interfaces;

public interface IRefreshTokenService
{
    Task<bool> ValidateRefreshTokenAsync(Guid userId, string refreshToken);
}