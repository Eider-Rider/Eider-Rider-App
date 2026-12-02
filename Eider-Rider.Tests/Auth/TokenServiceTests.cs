using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Eider_Rider.Core.Auth.Services;
using Eider_Rider.Core.Auth.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Eider_Rider.Tests.Auth;

public sealed class TokenServiceTests
{
    private const string SigningKey = "a-test-signing-key-that-is-at-least-32-characters";

    [Fact]
    public async Task GenerateAccessToken_CreatesSignedTokenWithConfiguredIssuerAudienceAndClaims()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var settings = CreateSettings();
        var service = new TokenService(Options.Create(settings), dbContext);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, "Passenger")
        };

        var token = await service.GenerateAccessToken(claims);
        var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        }, out var validatedToken);

        Assert.IsType<JwtSecurityToken>(validatedToken);
        Assert.Equal(settings.Issuer, ((JwtSecurityToken)validatedToken).Issuer);
        Assert.Equal(claims[0].Value, principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("Passenger", principal.FindFirst(ClaimTypes.Role)?.Value);
    }

    [Fact]
    public async Task GenerateRefreshToken_ReturnsUniqueBase64TokenWithConfiguredExpiration()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var settings = CreateSettings();
        var service = new TokenService(Options.Create(settings), dbContext);
        var before = DateTime.UtcNow;

        var (token, expiration) = await service.GenerateRefreshToken();

        Assert.Equal(44, token.Length);
        Assert.Equal(32, Convert.FromBase64String(token).Length);
        Assert.InRange(expiration, before.AddDays(settings.RefreshTokenExpiresInDays),
            DateTime.UtcNow.AddDays(settings.RefreshTokenExpiresInDays).AddSeconds(1));
        Assert.NotEqual(token, (await service.GenerateRefreshToken()).Item1);
    }

    private static JwtSettings CreateSettings() => new()
    {
        Key = SigningKey,
        Issuer = "Eider-Rider.Tests",
        Audience = "Eider-Rider.Tests.Client",
        ExpirationMinutes = 15,
        RefreshTokenExpiresInDays = 30
    };
}
