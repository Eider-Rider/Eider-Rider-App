using DispatchR.Abstractions.Send;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Cars;

namespace Eider_Rider.Core.Cars.Commands;

public record CreateCarCommand : IRequest<CreateCarCommand, Task<Guid>>
{
    public required string Name { get; init; }
    public required int Seats { get; init; }
    public required decimal FuelConsumption { get; init; }
    public required string RegistrationNumber { get; init; }
    public required Guid UserId { get; init; }
}

internal sealed class CreateCarCommandHandler : IRequestHandler<CreateCarCommand, Task<Guid>>
{
    private readonly EiderRiderDbContext _dbContext;

    public CreateCarCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> Handle(CreateCarCommand request, CancellationToken cancellationToken)
    {
        var newCar = new CarEntity
        {
            DriverId = request.UserId,
            Name = request.Name,
            Seats = request.Seats,
            FuelConsumption = request.FuelConsumption,
            RegistrationNumber = request.RegistrationNumber,
        };
        
        _dbContext.Add(newCar);
        await  _dbContext.SaveChangesAsync(cancellationToken);
        
        return newCar.Id;
    }
}