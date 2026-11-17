using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Routes.Results;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Routes.Queries;

public record GetAllRoutesByUserIdQuery : IRequest<GetAllRoutesByUserIdQuery, Task<IEnumerable<RouteDto>>>
{
    public required Guid DriverId { get; init; }
}

internal class GetAllRoutesByUserIdQueryHandler : IRequestHandler<GetAllRoutesByUserIdQuery, Task<IEnumerable<RouteDto>>>
{
    private readonly EiderRiderDbContext _context;

    public GetAllRoutesByUserIdQueryHandler(EiderRiderDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<RouteDto>> Handle(GetAllRoutesByUserIdQuery request, CancellationToken ct)
    {
        return await _context.Routes
            .Where(x => x.DriverId == request.DriverId)
            .Select(x => new RouteDto
            {
                Id = x.Id,
                StartAddressName = x.StartAddressName,
                StartLongitude = x.Start.X,
                StartLatitude = x.Start.Y,
                EndAddressName = x.EndAddressName,
                EndLongitude = x.End.X,
                EndLatitude = x.End.Y,
                Distance = x.Distance,
                DepartureTime = x.DepartureTime,
                ArrivalTime = x.ArrivalTime
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }
}