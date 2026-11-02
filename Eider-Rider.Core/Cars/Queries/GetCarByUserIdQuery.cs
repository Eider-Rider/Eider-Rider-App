using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Cars.Results;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Cars.Queries;

public record GetCarByUserIdQuery : IRequest<GetCarByUserIdQuery, Task<CarDto>>
{
    public required Guid DriverId { get; init; }
}

internal sealed class GetCarByUserIdQueryHandler : IRequestHandler<GetCarByUserIdQuery, Task<CarDto>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetCarByUserIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CarDto> Handle(GetCarByUserIdQuery request, CancellationToken ct)
    {
        var car = await _dbContext.Cars
            .Where(x => x.DriverId == request.DriverId)
            .Select(x => new CarDto
            {
                FuelConsumption = x.FuelConsumption,
                Name = x.Name,
                RegistrationNumber = x.RegistrationNumber,
                Seats = x.Seats,
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        
        return car ?? throw new EntityNotFoundException("Car not found for ID: " + request.DriverId);
    }
}