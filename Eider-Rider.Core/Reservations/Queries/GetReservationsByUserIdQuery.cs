using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Reservations.Results;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Reservations.Queries;

public record GetReservationsByUserIdQuery : IRequest<GetReservationsByUserIdQuery, Task<IEnumerable<ReservationDto>>>
{
    public required Guid PassengerId { get; init; }
}

internal class GetReservationsByUserIdQueryHandler : IRequestHandler<GetReservationsByUserIdQuery, Task<IEnumerable<ReservationDto>>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetReservationsByUserIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<ReservationDto>> Handle(GetReservationsByUserIdQuery request, CancellationToken ct)
    {
        return await _dbContext.Reservations
            .Where(x => x.PassengerId == request.PassengerId)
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
                ArrivalTime = x.Route.ArrivalTime,
                DriverPhoneNumber = x.Status == ReservationStatus.Accepted ? x.Route.Driver.PhoneNumber : null
            })
            .AsNoTracking()
            .OrderByDescending(x => x.DepartureTime)
            .ToListAsync(ct);
    }
}