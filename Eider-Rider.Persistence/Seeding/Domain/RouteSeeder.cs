using Eider_Rider.Persistence.Domain.Routes;
using Eider_Rider.Persistence.Seeding.Locations;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Persistence.Seeding.Domain;

public class RouteSeeder
{
    private const int TargetRouteCount = 100;

    public static async ValueTask SeedRoutesAsync(EiderRiderDbContext context)
    {
        var existingRouteCount = await context.Routes.CountAsync();
        var routesToSeed = TargetRouteCount - existingRouteCount;
        if (routesToSeed <= 0)
        {
            return;
        }

        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var locations = LocationImporter.Import().ToList();

        var driverRoleName = RoleNames.Driver.ToString();

        var driverIds = await context.Users
            .Join(context.UserRoles, u => u.Id, ur => ur.UserId, (u, ur) => new { u.Id, ur.RoleId })
            .Join(context.Roles, x => x.RoleId, r => r.Id, (x, r) => new { x.Id, r.Name })
            .Where(x => x.Name == driverRoleName)
            .Select(x => x.Id)
            .Distinct()
            .ToListAsync();

        if (locations.Count < 2 || driverIds.Count == 0)
        {
            return;
        }

        var routes = new List<RouteEntity>(routesToSeed);
        for (var index = 0; index < routesToSeed; index++)
        {
            var startIndex = Random.Shared.Next(locations.Count);
            var endIndex = Random.Shared.Next(locations.Count - 1);
            if (endIndex >= startIndex)
            {
                endIndex++;
            }

            var startLocation = locations[startIndex];
            var endLocation = locations[endIndex];
            var driverId = driverIds[Random.Shared.Next(driverIds.Count)];
            var departureTime = DateTimeOffset.UtcNow.AddDays(Random.Shared.Next(1, 30));

            routes.Add(new RouteEntity
            {
                Id = Guid.NewGuid(),
                StartAddressName = startLocation.Address,
                Start = geometryFactory.CreatePoint(new Coordinate(startLocation.Longitude, startLocation.Latitude)),
                EndAddressName = endLocation.Address,
                End = geometryFactory.CreatePoint(new Coordinate(endLocation.Longitude, endLocation.Latitude)),
                DriverId = driverId,
                CreatedById = driverId,
                DepartureTime = departureTime,
                Path = geometryFactory.CreateLineString(new[]
                {
                    new Coordinate(startLocation.Longitude, startLocation.Latitude),
                    new Coordinate(endLocation.Longitude, endLocation.Latitude)
                }),
                Distance = 0.0,
                ArrivalTime = departureTime.AddHours(1)
            });
        }

        context.Routes.AddRange(routes);
        await context.SaveChangesAsync();
    }
}