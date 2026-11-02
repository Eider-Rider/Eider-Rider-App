using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Reservations.Commands;

public record CreateReservationCommand : IRequest<CreateReservationCommand, Task<Guid>>
{
    public required Guid RouteId { get; init; }
    public required Guid PassengerId { get; init; }
    public required Point PickupPoint { get; init; }
    public required Point DropOffPoint { get; init; }
}

internal class CreateReservationCommandHandler : IRequestHandler<CreateReservationCommand, Task<Guid>>
{
    private readonly EiderRiderDbContext _dbContext;

    public CreateReservationCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> Handle(CreateReservationCommand request, CancellationToken ct)
    {
        var routeId = await _dbContext.Routes
            .FirstOrDefaultAsync(x => x.Id == request.RouteId, ct);

        if (routeId is null)
        {
            throw new EntityNotFoundException("Route not found for ID: " + request.RouteId);
        }

        var reservation = new ReservationEntity
        {
            RouteId = request.RouteId,
            PassengerId = request.PassengerId,
            Status = ReservationStatus.Pending,
            PickupPoint = request.PickupPoint,
            DropOffPoint = request.DropOffPoint
        };

        _dbContext.Add(reservation);
        await _dbContext.SaveChangesAsync(ct);
        
        return reservation.Id;
    }
}