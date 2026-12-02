using DispatchR.Abstractions.Send;
using Eider_Rider.Core.Routes.Services;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Routes;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Commands;

public record CreateRouteCommand : IRequest<CreateRouteCommand, Task<Guid>>
{
    public required Guid DriverId { get; init; }
    public required string StartAddressName { get; init; }
    public required Point Start { get; init; }
    public required string EndAddressName { get; init; }
    public required Point End { get; init; }
    public required DateTimeOffset DepartureTime { get; init; }
    public required DateTimeOffset ArrivalTime { get; init; }
}

internal class CreateRouteCommandHandler : IRequestHandler<CreateRouteCommand, Task<Guid>>
{
    private readonly EiderRiderDbContext _dbContext;

    public CreateRouteCommandHandler(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Guid> Handle(CreateRouteCommand request, CancellationToken ct)
    {
        var calculationRequest = new RouteCalculator.RouteLengthCalculationRequest
        {
            Start = request.Start,
            End = request.End
        };

        var calculatedRoute = await RouteCalculator.CalculateRouteAsync(_dbContext, calculationRequest, ct);

        var route = new RouteEntity
        {
            DriverId = request.DriverId,
            StartAddressName = request.StartAddressName,
            Start = request.Start,
            EndAddressName = request.EndAddressName,
            End = request.End,
            DepartureTime = request.DepartureTime,
            ArrivalTime = request.ArrivalTime,
            Distance = calculatedRoute.Distance,
            Path = calculatedRoute.Path
        };

        _dbContext.Routes.Add(route);
        await _dbContext.SaveChangesAsync(ct);

        return route.Id;
    }
}