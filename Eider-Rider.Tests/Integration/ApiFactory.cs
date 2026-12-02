using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using DispatchR.Extensions;
using Eider_Rider.Api.Controllers;
using Eider_Rider.Core;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Eider_Rider.Tests.Integration;

internal sealed class ApiFactory : IAsyncDisposable
{
    private const string Issuer = "integration-tests";
    private const string Audience = "integration-test-client";
    private const string Key = "integration-tests-signing-key-at-least-32-bytes";
    private readonly WebApplication _app;

    public ApiFactory()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = Issuer,
            ["JwtSettings:Audience"] = Audience,
            ["JwtSettings:Key"] = Key,
            ["JwtSettings:ExpirationMinutes"] = "15",
            ["JwtSettings:RefreshTokenExpiresInDays"] = "7"
        });

        builder.Services.AddCoreServices(builder.Configuration);
        builder.Services.RemoveAll<DbContextOptions<EiderRiderDbContext>>();
        builder.Services.RemoveAll<IDbContextOptionsConfiguration<EiderRiderDbContext>>();
        var databaseName = Guid.NewGuid().ToString();
        builder.Services.AddDbContext<EiderRiderDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));
        builder.Services.AddDispatchR(options =>
            options.Assemblies.Add(typeof(Eider_Rider.Core.ServiceExtensions).Assembly));
        builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidIssuer = Issuer,
                    ValidAudience = Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
                    NameClaimType = ClaimTypes.NameIdentifier,
                    RoleClaimType = ClaimTypes.Role
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(PolicyNames.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(PolicyNames.Admin));
            options.AddPolicy(PolicyNames.Authenticated, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PolicyNames.Passenger, policy => policy.RequireAuthenticatedUser().RequireRole(PolicyNames.Passenger));
            options.AddPolicy(PolicyNames.Driver, policy => policy.RequireAuthenticatedUser().RequireRole(PolicyNames.Driver));
        });

        _app = builder.Build();
        _app.MapUsers();
        _app.MapCars();
        _app.MapReservations();
        _app.MapRoutes();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.Start();
    }

    public IServiceProvider Services => _app.Services;

    public HttpClient CreateClient()
    {
        var client = _app.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        return client;
    }

    public HttpClient CreateAuthenticatedClient(Guid userId, string role)
    {
        var client = CreateClient();
        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
