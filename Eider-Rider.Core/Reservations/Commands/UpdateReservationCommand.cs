using DispatchR.Abstractions.Send;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Reservations.Commands;

public enum UpdateReservationResult
{
    Updated,
    NotFound,
    CarNotFound,
    NoSeatsAvailable
}

public record UpdateReservationCommand : IRequest<UpdateReservationCommand, Task<UpdateReservationResult>>
{
    public required Guid ReservationId { get; init; }
    public required Guid DriverId { get; init; }
    public required ReservationStatus Status { get; init; }
    public required Point PickupPoint { get; init; }
    public required Point DropOffPoint { get; init; }
}

internal class UpdateReservationCommandHandler : IRequestHandler<UpdateReservationCommand, Task<UpdateReservationResult>>
{
    private readonly EiderRiderDbContext _dbContext;

    public UpdateReservationCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UpdateReservationResult> Handle(UpdateReservationCommand request, CancellationToken ct)
    {
        var reservation = await _dbContext.Reservations
            .Include(x => x.Route)
                .ThenInclude(x => x.Driver)
                    .ThenInclude(x => x.Car)
            .FirstOrDefaultAsync(x => x.Id == request.ReservationId && x.Route.DriverId == request.DriverId, ct);

        if (reservation is null)
        {
            return UpdateReservationResult.NotFound;
        }

        if (request.Status == ReservationStatus.Accepted && reservation.Status != ReservationStatus.Accepted)
        {
            var car = reservation.Route.Driver.Car;
            if (car is null)
            {
                return UpdateReservationResult.CarNotFound;
            }

            var acceptedReservations = await _dbContext.Reservations
                .CountAsync(x => x.RouteId == reservation.RouteId
                    && x.Status == ReservationStatus.Accepted
                    && x.Id != reservation.Id, ct);

            if (acceptedReservations >= car.Seats)
            {
                return UpdateReservationResult.NoSeatsAvailable;
            }
        }
        
        reservation.Status = request.Status;
        reservation.PickupPoint = request.PickupPoint;
        reservation.DropOffPoint = request.DropOffPoint;
        
        await _dbContext.SaveChangesAsync(ct);
        return UpdateReservationResult.Updated;
    }
}