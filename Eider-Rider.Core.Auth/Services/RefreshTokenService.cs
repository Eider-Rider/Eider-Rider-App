using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Auth.Services;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly EiderRiderDbContext _context;

    public RefreshTokenService(EiderRiderDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ValidateRefreshTokenAsync(Guid userId, string refreshToken)
    {
        var tokenEntity = await _context.RefreshTokens
            .Where(x => x.UserId == userId && x.ExpiresAt > DateTime.UtcNow)
            .Select(x => new
            {
                x.Token,
                x.ExpiresAt
            })
            .AsNoTracking()
            .FirstAsync();
        
        return tokenEntity.Token == refreshToken;
    }
}