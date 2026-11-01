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
    public required Point DropoffPoint { get; init; }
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
            .FirstOrDefaultAsync(x => x.Id == request.ReservationId, ct);

        if (reservation is null)
        {
            throw new EntityNotFoundException("Reservation not found for ID: " + request.ReservationId);
        }
        
        reservation.Status = request.Status;
        reservation.PickupPoint = request.PickupPoint;
        reservation.DropOffPoint = request.DropoffPoint;
        
        await _dbContext.SaveChangesAsync(ct);
    }
}