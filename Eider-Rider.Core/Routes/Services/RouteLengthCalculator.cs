using Eider_Rider.Core.Routes.Results;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Services;

public class RouteLengthCalculator
{
    public record RouteLengthCalculationRequest
    {
        public required Point Start { get; init; }
        public required Point End { get; init; }
    }
    
    public static async Task<double> CalculateRouteLength(RouteLengthCalculationRequest request, CancellationToken ct)
    {
        await Task.Delay(1, ct);
        return 0;
    }
}