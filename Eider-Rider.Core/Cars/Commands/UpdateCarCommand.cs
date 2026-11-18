using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Cars.Commands;

public record UpdateCarCommand : IRequest<UpdateCarCommand, Task>
{
    public required Guid DriverId { get; init; }
    public required string Name { get; init; }
    public required int Seats { get; init; }
    public required decimal FuelConsumption { get; init; }
    public required string RegistrationNumber { get; init; }
}

internal class UpdateCarCommandHandler : IRequestHandler<UpdateCarCommand, Task>
{
    private readonly EiderRiderDbContext _dbContext;

    public UpdateCarCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Handle(UpdateCarCommand request, CancellationToken ct)
    {
        var car = await _dbContext.Cars
            .Where(x => x.DriverId == request.DriverId)
            .FirstOrDefaultAsync(ct);
        
        if (car is null)
        {
            throw new EntityNotFoundException("Car not found for driver ID: " + request.DriverId);
        }
        
        car.Name = request.Name;
        car.Seats = request.Seats;
        car.FuelConsumption = request.FuelConsumption;
        car.RegistrationNumber = request.RegistrationNumber;
        
        await _dbContext.SaveChangesAsync(ct);
    }
}