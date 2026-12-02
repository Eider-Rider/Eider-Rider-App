using Eider_Rider.Core.Auth.Services;
using Eider_Rider.Core.Auth.Settings;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Eider_Rider.Tests.Auth;

public sealed class RefreshTokenServiceTests
{
    [Fact]
    public async Task GetUserIdForValidRefreshTokenAsync_ReturnsOwnerForUnexpiredToken()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var user = new UserEntity { Id = Guid.NewGuid(), UserName = "passenger" };
        dbContext.AddRange(user, new RefreshTokenEntity
        {
            Token = "valid-token",
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        });
        await dbContext.SaveChangesAsync();

        var service = new RefreshTokenService(dbContext);

        var actual = await service.GetUserIdForValidRefreshTokenAsync("valid-token");

        Assert.Equal(user.Id, actual);
    }

    [Fact]
    public async Task GetUserIdForValidRefreshTokenAsync_ReturnsNullForExpiredOrUnknownToken()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var user = new UserEntity { Id = Guid.NewGuid(), UserName = "passenger" };
        dbContext.AddRange(user, new RefreshTokenEntity
        {
            Token = "expired-token",
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
        });
        await dbContext.SaveChangesAsync();

        var service = new RefreshTokenService(dbContext);

        Assert.Null(await service.GetUserIdForValidRefreshTokenAsync("expired-token"));
        Assert.Null(await service.GetUserIdForValidRefreshTokenAsync("unknown-token"));
    }

    [Fact]
    public async Task SaveRefreshTokenAsync_ReplacesExistingTokenForUser()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var user = new UserEntity { Id = Guid.NewGuid(), UserName = "passenger" };
        dbContext.AddRange(user, new RefreshTokenEntity
        {
            Token = "old-token",
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        });
        await dbContext.SaveChangesAsync();

        var service = new TokenService(
            Options.Create(new JwtSettings
            {
                Key = "test-key",
                Issuer = "issuer",
                Audience = "audience",
                ExpirationMinutes = 15,
                RefreshTokenExpiresInDays = 30
            }),
            dbContext);

        await service.SaveRefreshTokenAsync("new-token", user.Id, DateTime.UtcNow.AddDays(30));

        var tokens = await dbContext.RefreshTokens.ToListAsync();
        var token = Assert.Single(tokens);
        Assert.Equal("new-token", token.Token);
    }
}
