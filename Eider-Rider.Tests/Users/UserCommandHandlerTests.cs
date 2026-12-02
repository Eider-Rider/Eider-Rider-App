using Eider_Rider.Core.Auth.Services;
using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Users.Commands;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Eider_Rider.Tests.Users;

public sealed class UserCommandHandlerTests
{
    private const string Password = "Strong1!";

    [Fact]
    public async Task Login_ReturnsTokensForValidCredentials()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<RoleEntity>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>();
        await roleManager.CreateAsync(new RoleEntity { Name = RoleNames.Passenger.ToString() });
        var user = new UserEntity
        {
            UserName = "rider",
            Email = "rider@example.test",
            PhoneNumber = "123456789"
        };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, RoleNames.Passenger.ToString())).Succeeded);

        var handler = new LoginCommandHandler(
            IdentityTestServices.CreateTokenService(dbContext),
            userManager,
            scope.ServiceProvider.GetRequiredService<SignInManager<UserEntity>>());
        var result = await handler.Handle(new LoginCommand
        {
            Email = user.Email,
            Password = Password
        }, CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.Equal(result.RefreshToken, dbContext.RefreshTokens.Single().Token);
        Assert.Equal(user.Id, dbContext.RefreshTokens.Single().UserId);
    }

    [Fact]
    public async Task Login_ThrowsForUnknownUserOrIncorrectPassword()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var user = new UserEntity { UserName = "rider", Email = "rider@example.test" };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        var handler = new LoginCommandHandler(
            IdentityTestServices.CreateTokenService(
                scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>()),
            userManager,
            scope.ServiceProvider.GetRequiredService<SignInManager<UserEntity>>());

        var notFound = await Assert.ThrowsAsync<EntityNotFoundException>(() => handler.Handle(new LoginCommand
        {
            Email = "missing@example.test",
            Password = Password
        }, CancellationToken.None));
        Assert.Equal(System.Net.HttpStatusCode.NotFound, notFound.StatusCode);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(new LoginCommand
        {
            Email = user.Email!,
            Password = "Wrong1!"
        }, CancellationToken.None));
    }

    [Fact]
    public async Task Register_CreatesUserAssignsRoleAndIssuesTokens()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<RoleEntity>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>();
        Assert.True((await roleManager.CreateAsync(new RoleEntity { Name = RoleNames.Driver.ToString() })).Succeeded);

        var handler = new RegisterCommandHandler(userManager, roleManager,
            IdentityTestServices.CreateTokenService(dbContext));
        var result = await handler.Handle(new RegisterCommand
        {
            Email = "driver@example.test",
            Username = "driver",
            Password = Password,
            PhoneNumber = "987654321",
            Role = RoleNames.Driver
        }, CancellationToken.None);

        var user = Assert.Single(userManager.Users);
        Assert.Equal("driver@example.test", user.Email);
        Assert.Equal("driver", user.UserName);
        Assert.Equal("987654321", user.PhoneNumber);
        Assert.Equal(new[] { RoleNames.Driver.ToString() }, await userManager.GetRolesAsync(user));
        Assert.Equal(result.RefreshToken, dbContext.RefreshTokens.Single().Token);
    }

    [Fact]
    public async Task RefreshToken_RejectsInvalidToken()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>();
        var handler = new RefreshTokenCommandHandler(
            IdentityTestServices.CreateTokenService(dbContext),
            scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>(),
            new RefreshTokenService(dbContext));

        var exception = await Assert.ThrowsAsync<InvalidTokenException>(() => handler.Handle(
            new RefreshTokenCommand { RefreshToken = "invalid" }, CancellationToken.None));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task RefreshToken_RejectsTokenForMissingUser()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>();
        var handler = new RefreshTokenCommandHandler(
            IdentityTestServices.CreateTokenService(dbContext),
            scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>(),
            new FixedRefreshTokenService(Guid.NewGuid()));

        await Assert.ThrowsAsync<InvalidTokenException>(() => handler.Handle(
            new RefreshTokenCommand { RefreshToken = "valid-token-for-missing-user" }, CancellationToken.None));
    }

    [Fact]
    public async Task RefreshToken_IssuesNewTokensForValidTokenAndExistingUser()
    {
        await using var services = IdentityTestServices.Create();
        await using var scope = services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UserEntity>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<RoleEntity>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<Eider_Rider.Persistence.EiderRiderDbContext>();
        Assert.True((await roleManager.CreateAsync(new RoleEntity { Name = RoleNames.Passenger.ToString() })).Succeeded);
        var user = new UserEntity { UserName = "rider", Email = "rider@example.test" };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, RoleNames.Passenger.ToString())).Succeeded);
        await new TokenService(
            Microsoft.Extensions.Options.Options.Create(new Eider_Rider.Core.Auth.Settings.JwtSettings
            {
                Key = "test-key-that-is-at-least-32-characters-long",
                Issuer = "Eider-Rider.Tests",
                Audience = "Eider-Rider.Tests.Client",
                ExpirationMinutes = 15,
                RefreshTokenExpiresInDays = 30
            }), dbContext).SaveRefreshTokenAsync("old-token", user.Id, DateTime.UtcNow.AddDays(1));

        var handler = new RefreshTokenCommandHandler(
            IdentityTestServices.CreateTokenService(dbContext),
            userManager,
            new RefreshTokenService(dbContext));
        var result = await handler.Handle(new RefreshTokenCommand { RefreshToken = "old-token" },
            CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.NotEqual("old-token", result.RefreshToken);
        Assert.Single(dbContext.RefreshTokens);
        Assert.Equal(result.RefreshToken, dbContext.RefreshTokens.Single().Token);
    }

    private sealed class FixedRefreshTokenService(Guid userId) : IRefreshTokenService
    {
        public Task<Guid?> GetUserIdForValidRefreshTokenAsync(string refreshToken) =>
            Task.FromResult<Guid?>(userId);
    }
}
