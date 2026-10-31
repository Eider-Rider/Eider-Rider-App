using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Cars.Results;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Cars.Queries;

public record GetCarByIdQuery : IRequest<GetCarByIdQuery, Task<CarDto>>
{
    public required Guid CarId { get; init; }
}

internal sealed class GetCarByIdQueryHandler : IRequestHandler<GetCarByIdQuery, Task<CarDto>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetCarByIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CarDto> Handle(GetCarByIdQuery request, CancellationToken ct)
    {
        var car = await _dbContext.Cars
            .Where(x => x.Id == request.CarId)
            .Select(x => new CarDto
            {
                FuelConsumption = x.FuelConsumption,
                Name = x.Name,
                RegistrationNumber = x.RegistrationNumber,
                Seats = x.Seats,
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        
        return car ?? throw new EntityNotFoundException("Car not found for ID: " + request.CarId);
    }
}