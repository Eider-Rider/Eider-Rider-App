using Eider_Rider.Core.Auth;
using Eider_Rider.Core.Common;
using Eider_Rider.Core.Routes.Abstractions;
using Eider_Rider.Core.Routes.Services;
using Eider_Rider.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eider_Rider.Core;

public static class ServiceExtensions
{
    public static IServiceCollection AddCoreServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IRouteMatchingService, RouteMatchingService>();
        
        services.AddPersistence(configuration)
            .AddCommonServices()
            .AddAuthServices(configuration);
        
        return services;
    }
}