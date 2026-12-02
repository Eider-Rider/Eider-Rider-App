using System.Net;
using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Reservations.Commands;

public record DeleteReservationByIdCommand : IRequest<DeleteReservationByIdCommand, Task>
{
    public required Guid ReservationId { get; init; }
    public required Guid? PassengerId { get; init; }
}

internal class DeleteReservationByIdCommandHandler : IRequestHandler<DeleteReservationByIdCommand, Task>
{
    private readonly EiderRiderDbContext _dbContext;
    
    public DeleteReservationByIdCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task Handle(DeleteReservationByIdCommand request, CancellationToken cancellationToken)
    {
        var reservation = await _dbContext.Reservations
            .FirstOrDefaultAsync(x => x.Id == request.ReservationId &&
                                      (request.PassengerId == null || x.PassengerId == request.PassengerId),
                cancellationToken);
        
        if (reservation is null)
        {
            throw new EntityNotFoundException("Reservation not found for ID: " + request.ReservationId,
                HttpStatusCode.NotFound);
        }        
        
        _dbContext.Remove(reservation);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}