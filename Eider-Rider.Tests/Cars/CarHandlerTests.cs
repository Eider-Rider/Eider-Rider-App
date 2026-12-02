using Eider_Rider.Core.Cars.Commands;
using Eider_Rider.Core.Cars.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Eider_Rider.Tests.Cars;

public sealed class CarHandlerTests
{
    [Fact]
    public async Task CreateCar_PersistsRequestedCarAndReturnsItsId()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        dbContext.Add(driver);
        await dbContext.SaveChangesAsync();

        var handler = new CreateCarCommandHandler(dbContext);
        var id = await handler.Handle(new CreateCarCommand
        {
            UserId = driver.Id,
            Name = "Electric car",
            Seats = 4,
            FuelConsumption = 0.1m,
            RegistrationNumber = "EV-456"
        }, CancellationToken.None);

        var car = await dbContext.Cars.SingleAsync();
        Assert.Equal(id, car.Id);
        Assert.Equal(driver.Id, car.DriverId);
        Assert.Equal("Electric car", car.Name);
        Assert.Equal(4, car.Seats);
        Assert.Equal(0.1m, car.FuelConsumption);
        Assert.Equal("EV-456", car.RegistrationNumber);
    }

    [Fact]
    public async Task UpdateCar_UpdatesCarOwnedByDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var car = CoreTestData.Car(driver);
        dbContext.AddRange(driver, car);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateCarCommandHandler(dbContext);
        await handler.Handle(new UpdateCarCommand
        {
            DriverId = driver.Id,
            Name = "Updated car",
            Seats = 5,
            FuelConsumption = 7.2m,
            RegistrationNumber = "NEW-789"
        }, CancellationToken.None);

        Assert.Equal("Updated car", car.Name);
        Assert.Equal(5, car.Seats);
        Assert.Equal(7.2m, car.FuelConsumption);
        Assert.Equal("NEW-789", car.RegistrationNumber);
    }

    [Fact]
    public async Task UpdateCar_ThrowsWhenDriverHasNoCar()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new UpdateCarCommandHandler(dbContext);

        await Assert.ThrowsAsync<Eider_Rider.Core.Common.Exceptions.EntityNotFoundException>(() =>
            handler.Handle(new UpdateCarCommand
            {
                DriverId = Guid.NewGuid(),
                Name = "Car",
                Seats = 2,
                FuelConsumption = 5,
                RegistrationNumber = "NO-123"
            }, CancellationToken.None));
    }

    [Fact]
    public async Task GetCarByUserId_ReturnsCarForDriverOrNull()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        dbContext.AddRange(driver, CoreTestData.Car(driver));
        await dbContext.SaveChangesAsync();
        var handler = new GetCarByUserIdQueryHandler(dbContext);

        var result = await handler.Handle(new GetCarByUserIdQuery { DriverId = driver.Id }, CancellationToken.None);
        var missing = await handler.Handle(new GetCarByUserIdQuery { DriverId = Guid.NewGuid() }, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Test car", result.Name);
        Assert.Equal(3, result.Seats);
        Assert.Null(missing);
    }

    [Fact]
    public async Task GetCarByRouteId_ReturnsCarForRoute()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var route = CoreTestData.Route(driver);
        var car = CoreTestData.Car(driver);
        dbContext.AddRange(driver, route, car);
        await dbContext.SaveChangesAsync();

        var handler = new GetCarByRouteIdQueryHandler(dbContext);
        var result = await handler.Handle(new GetCarByRouteIdQuery { RouteId = route.Id }, CancellationToken.None);

        Assert.Equal("Test car", result.Name);
        Assert.Equal(3, result.Seats);
        Assert.Equal(6.5m, result.FuelConsumption);
        Assert.Equal("TEST-123", result.RegistrationNumber);
    }
}
