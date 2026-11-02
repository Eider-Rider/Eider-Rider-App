using Eider_Rider.Api.Controllers;

namespace Eider_Rider.Api.Extensions;

internal static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapUsers();
        endpoints.MapCars();
        
        return endpoints;
    }
}