using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Cars.Results;
using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Core.Cars.Queries;

//TODO: remove if not used in final version
public record GetCarByRouteIdQuery : IRequest<GetCarByRouteIdQuery, Task<CarDto>>
{
    public required Guid RouteId { get; init; }
}

internal sealed class GetCarByRouteIdQueryHandler : IRequestHandler<GetCarByRouteIdQuery, Task<CarDto>>
{
    private readonly EiderRiderDbContext _dbContext;

    public GetCarByRouteIdQueryHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CarDto> Handle(GetCarByRouteIdQuery request, CancellationToken ct)
    {
        var car = await _dbContext.Cars
            .Where(x => x.Driver.Routes.Any(route => route.Id == request.RouteId))
            .Select(x => new CarDto
            {
                FuelConsumption = x.FuelConsumption,
                Name = x.Name,
                RegistrationNumber = x.RegistrationNumber,
                Seats = x.Seats,
            })
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
        
        return car ?? throw new EntityNotFoundException("Car not found for route ID: " + request.RouteId);
    }
}