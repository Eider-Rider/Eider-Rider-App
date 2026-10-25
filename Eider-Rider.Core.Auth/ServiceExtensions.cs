using Eider_Rider.Core.Auth.Interfaces;
using Eider_Rider.Core.Auth.Services;
using Eider_Rider.Core.Auth.Settings;
using Eider_Rider.Core.Common.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eider_Rider.Core.Auth;

public static class ServiceExtensions
{
    public static IServiceCollection AddAuthServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptionsWithRequiredFieldsValidation<JwtSettings>(configuration);
        
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ITokenService, TokenService>();
        
        return services;
    }
}