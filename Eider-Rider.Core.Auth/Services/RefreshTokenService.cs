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

    public async Task<Guid?> GetUserIdForValidRefreshTokenAsync(string refreshToken)
    {
        return await _context.RefreshTokens
            .Where(x => x.Token == refreshToken && x.ExpiresAt > DateTime.UtcNow)
            .Select(x => new
            {
                x.UserId
            })
            .AsNoTracking()
            .Select(x => (Guid?)x.UserId)
            .SingleOrDefaultAsync();
    }
}