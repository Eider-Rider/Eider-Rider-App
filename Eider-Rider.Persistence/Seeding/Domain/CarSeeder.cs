using Bogus;
using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Persistence.Seeding.Domain;

public class CarSeeder
{
    public static async ValueTask SeedCarsAsync(EiderRiderDbContext context)
    {
        var driverRoleName = nameof(RoleNames.Driver);

        var driverIds = await context.Users
            .Join(context.UserRoles, user => user.Id, userRole => userRole.UserId,
                (user, userRole) => new { user.Id, userRole.RoleId })
            .Join(context.Roles, userRole => userRole.RoleId, role => role.Id,
                (userRole, role) => new { userRole.Id, role.Name })
            .Where(user => user.Name == driverRoleName)
            .Select(user => user.Id)
            .Distinct()
            .ToListAsync();

        if (driverIds.Count == 0)
        {
            return;
        }

        var existingCarDriverIds = await context.Cars
            .AsNoTracking()
            .Select(car => car.DriverId)
            .ToHashSetAsync();

        var driversWithoutCars = driverIds
            .Where(driverId => !existingCarDriverIds.Contains(driverId))
            .ToList();

        if (driversWithoutCars.Count == 0)
        {
            return;
        }

        var faker = new Faker("pl");
        var cars = driversWithoutCars.Select(driverId => new CarEntity
        {
            Id = Guid.NewGuid(),
            Name = $"{faker.Vehicle.Manufacturer()} {faker.Vehicle.Model()}",
            Seats = Random.Shared.Next(2, 8),
            FuelConsumption = Math.Round((decimal)(4 + Random.Shared.NextDouble() * 11), 1),
            RegistrationNumber = $"{faker.Random.String2(3, "ABCDEFGHIJKLMNOPQRSTUVWXYZ")}-{faker.Random.Number(1000, 9999)}",
            DriverId = driverId,
            CreatedById = driverId
        }).ToList();

        await context.Cars.AddRangeAsync(cars);
        await context.SaveChangesAsync();
    }
}