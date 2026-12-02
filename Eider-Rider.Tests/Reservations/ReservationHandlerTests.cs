using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Reservations.Commands;
using Eider_Rider.Core.Reservations.Queries;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Eider_Rider.Tests.Reservations;

public sealed class ReservationHandlerTests
{
    [Fact]
    public async Task CreateReservation_PersistsPendingReservation()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var passenger = CoreTestData.User("passenger");
        var route = CoreTestData.Route(driver);
        dbContext.AddRange(driver, passenger, route);
        await dbContext.SaveChangesAsync();

        var pickup = CoreTestData.Point(12, 34);
        var dropOff = CoreTestData.Point(56, 78);
        var handler = new CreateReservationCommandHandler(dbContext);
        var id = await handler.Handle(new CreateReservationCommand
        {
            RouteId = route.Id,
            PassengerId = passenger.Id,
            PickupPoint = pickup,
            DropOffPoint = dropOff
        }, CancellationToken.None);

        var reservation = await dbContext.Reservations.SingleAsync();
        Assert.Equal(id, reservation.Id);
        Assert.Equal(route.Id, reservation.RouteId);
        Assert.Equal(passenger.Id, reservation.PassengerId);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(pickup, reservation.PickupPoint);
        Assert.Equal(dropOff, reservation.DropOffPoint);
    }

    [Fact]
    public async Task CreateReservation_ThrowsWhenRouteDoesNotExist()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new CreateReservationCommandHandler(dbContext);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => handler.Handle(new CreateReservationCommand
        {
            RouteId = Guid.NewGuid(),
            PassengerId = Guid.NewGuid(),
            PickupPoint = CoreTestData.Point(),
            DropOffPoint = CoreTestData.Point()
        }, CancellationToken.None));

        Assert.Empty(await dbContext.Reservations.ToListAsync());
    }

    [Fact]
    public async Task DeleteReservation_RequiresPassengerOwnershipUnlessPassengerIdIsNull()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var passenger = CoreTestData.User("passenger");
        var route = CoreTestData.Route(driver);
        var reservation = CoreTestData.Reservation(route, passenger);
        dbContext.AddRange(driver, passenger, route, reservation);
        await dbContext.SaveChangesAsync();
        var handler = new DeleteReservationByIdCommandHandler(dbContext);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => handler.Handle(
            new DeleteReservationByIdCommand { ReservationId = reservation.Id, PassengerId = Guid.NewGuid() },
            CancellationToken.None));
        Assert.Equal(System.Net.HttpStatusCode.NotFound, exception.StatusCode);

        await handler.Handle(new DeleteReservationByIdCommand
        {
            ReservationId = reservation.Id,
            PassengerId = null
        }, CancellationToken.None);

        Assert.Empty(await dbContext.Reservations.ToListAsync());
    }

    [Fact]
    public async Task GetReservationsByUserId_FiltersOrdersAndHidesDriverPhoneUntilAccepted()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var passenger = CoreTestData.User("passenger");
        var otherPassenger = CoreTestData.User("other-passenger");
        var laterRoute = CoreTestData.Route(driver, DateTimeOffset.UtcNow.AddDays(2));
        var earlierRoute = CoreTestData.Route(driver, DateTimeOffset.UtcNow.AddDays(1));
        var accepted = CoreTestData.Reservation(laterRoute, passenger, ReservationStatus.Accepted);
        var pending = CoreTestData.Reservation(earlierRoute, passenger);
        dbContext.AddRange(driver, passenger, otherPassenger, laterRoute, earlierRoute, accepted, pending,
            CoreTestData.Reservation(laterRoute, otherPassenger));
        await dbContext.SaveChangesAsync();

        var handler = new GetReservationsByUserIdQueryHandler(dbContext);
        var result = (await handler.Handle(new GetReservationsByUserIdQuery { PassengerId = passenger.Id },
            CancellationToken.None)).ToArray();

        Assert.Equal(2, result.Length);
        Assert.Equal(accepted.Id, result[0].ReservationId);
        Assert.Equal(driver.PhoneNumber, result[0].DriverPhoneNumber);
        Assert.Equal(ReservationStatus.Accepted, result[0].Status);
        Assert.Equal(pending.Id, result[1].ReservationId);
        Assert.Null(result[1].DriverPhoneNumber);
        Assert.Equal(11, result[0].PickupLongitude);
        Assert.Equal(21, result[0].PickupLatitude);
        Assert.Equal("Start", result[0].RouteStartAddressName);
        Assert.Equal("End", result[0].RouteEndAddressName);
    }

    [Fact]
    public async Task GetReservationsByRouteId_FiltersByRouteAndDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var otherDriver = CoreTestData.User("other-driver");
        var passenger = CoreTestData.User("passenger");
        var route = CoreTestData.Route(driver);
        var otherRoute = CoreTestData.Route(otherDriver);
        var reservation = CoreTestData.Reservation(route, passenger);
        dbContext.AddRange(driver, otherDriver, passenger, route, otherRoute, reservation,
            CoreTestData.Reservation(otherRoute, passenger));
        await dbContext.SaveChangesAsync();

        var handler = new GetReservationsByRouteIdQueryHandler(dbContext);
        var found = (await handler.Handle(new GetReservationsByRouteIdQuery
        {
            RouteId = route.Id,
            DriverId = driver.Id
        }, CancellationToken.None)).ToArray();
        var unauthorized = await handler.Handle(new GetReservationsByRouteIdQuery
        {
            RouteId = route.Id,
            DriverId = otherDriver.Id
        }, CancellationToken.None);

        Assert.Equal(reservation.Id, Assert.Single(found).ReservationId);
        Assert.Empty(unauthorized);
    }
}
