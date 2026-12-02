using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Routes.Queries;

public record GetRoutePathQuery : IRequest<GetRoutePathQuery, Task<double[][]?>>
{
    public required Guid RouteId { get; init; }
    public required Guid DriverId { get; init; }
}

internal class GetRoutePathQueryHandler : IRequestHandler<GetRoutePathQuery, Task<double[][]?>>
{
    private readonly EiderRiderDbContext _context;

    public GetRoutePathQueryHandler(EiderRiderDbContext context)
    {
        _context = context;
    }

    public async Task<double[][]?> Handle(GetRoutePathQuery request, CancellationToken ct)
    {
        var route = await _context.Routes
            .AsNoTracking()
            .Where(x => x.Id == request.RouteId && x.DriverId == request.DriverId)
            .Select(x => new { x.Path })
            .FirstOrDefaultAsync(ct);

        if (route is null)
        {
            throw new EntityNotFoundException("Route not found for ID: " + request.RouteId);
        }

        var path = route.Path ?? throw new InvalidOperationException(
            "Route has no path for ID: " + request.RouteId);

        return path.Coordinates
            .Select(coordinate => new[] { coordinate.X, coordinate.Y })
            .ToArray();
    }
}