using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Reservations.Commands;

public record UpdateReservationCommand : IRequest<UpdateReservationCommand, Task>
{
    public required Guid ReservationId { get; init; }
    public required ReservationStatus Status { get; init; }
    public required Point PickupPoint { get; init; }
    public required Point DropOffPoint { get; init; }
}

internal class UpdateReservationCommandHandler : IRequestHandler<UpdateReservationCommand, Task>
{
    private readonly EiderRiderDbContext _dbContext;

    public UpdateReservationCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(UpdateReservationCommand request, CancellationToken ct)
    {
        var reservation = await _dbContext.Reservations
            .Include(x => x.Route)
                .ThenInclude(x => x.Driver)
                    .ThenInclude(x => x.Car)
            .FirstOrDefaultAsync(x => x.Id == request.ReservationId, ct);

        if (reservation is null)
        {
            throw new EntityNotFoundException("Reservation not found for ID: " + request.ReservationId);
        }

        if (request.Status == ReservationStatus.Accepted)
        {
            var car = reservation.Route.Driver.Car;

            var acceptedReservations = await _dbContext.Reservations
                .CountAsync(x => x.RouteId == reservation.RouteId
                    && x.Status == ReservationStatus.Accepted
                    && x.Id != reservation.Id, ct);

            if (acceptedReservations >= car.Seats)
            {
                throw new InvalidOperationException("There are no seats left for this route.");
            }
        }
        
        reservation.Status = request.Status;
        reservation.PickupPoint = request.PickupPoint;
        reservation.DropOffPoint = request.DropOffPoint;
        
        await _dbContext.SaveChangesAsync(ct);
    }
}