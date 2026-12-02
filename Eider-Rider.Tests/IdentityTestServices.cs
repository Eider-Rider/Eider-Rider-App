using Eider_Rider.Core.Auth.Services;
using Eider_Rider.Core.Auth.Settings;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Eider_Rider.Tests;

internal static class IdentityTestServices
{
    public static ServiceProvider Create()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddAuthenticationCore();
        services.AddDbContext<EiderRiderDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<UserEntity>()
            .AddRoles<RoleEntity>()
            .AddEntityFrameworkStores<EiderRiderDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        return services.BuildServiceProvider();
    }

    public static TokenService CreateTokenService(EiderRiderDbContext dbContext) =>
        new(Options.Create(new JwtSettings
        {
            Key = "test-key-that-is-at-least-32-characters-long",
            Issuer = "Eider-Rider.Tests",
            Audience = "Eider-Rider.Tests.Client",
            ExpirationMinutes = 15,
            RefreshTokenExpiresInDays = 30
        }), dbContext);
}
