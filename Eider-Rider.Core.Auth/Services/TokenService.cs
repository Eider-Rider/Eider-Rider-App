using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Auth.Settings;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

namespace Eider_Rider.Core.Auth.Services;

public class TokenService : ITokenService
{
    private readonly JwtSettings _jwtSettings;
    private readonly EiderRiderDbContext _dbContext;
    
    public TokenService(IOptions<JwtSettings> jwtSettings, EiderRiderDbContext dbContext)
    {
        _jwtSettings = jwtSettings.Value;
        _dbContext = dbContext;
    }
    
    public Task<string> GenerateAccessToken(IEnumerable<Claim> claims)
    {
        var expiration = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        
        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: expiration,
            signingCredentials: credentials
        );

        return Task.FromResult(new JwtSecurityTokenHandler().WriteToken(token));
    }

    public Task<(string, DateTime)> GenerateRefreshToken()
    {
        var randomNumber = RandomNumberGenerator.GetBytes(32);
        
        return Task.FromResult((Convert.ToBase64String(randomNumber), DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiresInDays)));
    }

    public async Task SaveRefreshTokenAsync(string refreshToken, Guid userId, DateTime expirationDate)
    {
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (existingToken is not null)
        {
            _dbContext.RefreshTokens.Remove(existingToken);
        }

        var refreshTokenEntity = new RefreshTokenEntity
        {
            Token = refreshToken,
            ExpiresAt = expirationDate,
            UserId = userId
        };

        _dbContext.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync();
    }
}