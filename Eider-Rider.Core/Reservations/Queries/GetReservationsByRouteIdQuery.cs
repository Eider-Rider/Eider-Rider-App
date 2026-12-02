using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Reservations.Results;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Reservations.Queries;

public record GetReservationsByRouteIdQuery : IRequest<GetReservationsByRouteIdQuery, Task<IEnumerable<ReservationDto>>>
{
    public required Guid RouteId { get; init; }
    public required Guid DriverId { get; init; }
}

internal class GetReservationsByRouteIdQueryHandler : IRequestHandler<GetReservationsByRouteIdQuery, Task<IEnumerable<ReservationDto>>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetReservationsByRouteIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<ReservationDto>> Handle(GetReservationsByRouteIdQuery request, CancellationToken ct)
    {
        return await _dbContext.Reservations
            .Where(x => x.RouteId == request.RouteId && x.Route.DriverId == request.DriverId)
            .Select(x => new ReservationDto
            {
                ReservationId = x.Id,
                PickupLongitude = x.PickupPoint.X,
                PickupLatitude = x.PickupPoint.Y,
                DropOffLongitude = x.DropOffPoint.X,
                DropOffLatitude = x.DropOffPoint.Y,
                Status = x.Status,
                RouteStartAddressName = x.Route.StartAddressName,
                RouteEndAddressName = x.Route.EndAddressName,
                DepartureTime = x.Route.DepartureTime,
                ArrivalTime = x.Route.ArrivalTime
            })
            .AsNoTracking()
            .ToListAsync(ct);
    }
}