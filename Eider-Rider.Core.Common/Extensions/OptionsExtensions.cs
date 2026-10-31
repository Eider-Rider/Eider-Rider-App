using Eider_Rider.Core.Common.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eider_Rider.Core.Common.Extensions;

public static class OptionsExtensions
{
    public static IServiceCollection AddOptionsWithRequiredFieldsValidation<T>(
        this IServiceCollection services, IConfiguration configuration
        ) where T : class, IEiderRiderOptions
    {
        services.AddOptions<T>()
            .Bind(configuration.GetSection(T.SectionName))
            .ValidateOnStart()
            .ValidateDataAnnotations();
        
        return services;
    }
}