using Eider_Rider.Core.Common.Abstractions;
using Eider_Rider.Core.Common.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace Eider_Rider.Core.Common;

public static class ServiceExtensions
{
    public static IServiceCollection AddCommonServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizedUserProvider, AuthorizedUserProvider>();
        
        return services;
    }
}