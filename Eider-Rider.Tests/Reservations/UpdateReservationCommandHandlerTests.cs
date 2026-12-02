using Eider_Rider.Core.Reservations.Commands;
using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Routes;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Eider_Rider.Tests.Reservations;

public sealed class UpdateReservationCommandHandlerTests
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task Handle_ReturnsNotFound_WhenReservationDoesNotBelongToDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driverId = Guid.NewGuid();
        var (route, reservation) = await SeedReservationAsync(dbContext, driverId);

        var handler = new UpdateReservationCommandHandler(dbContext);
        var result = await handler.Handle(CreateRequest(reservation.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(UpdateReservationResult.NotFound, result);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public async Task Handle_ReturnsCarNotFound_WhenAcceptingWithoutDriverCar()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driverId = Guid.NewGuid();
        var (_, reservation) = await SeedReservationAsync(dbContext, driverId);

        var handler = new UpdateReservationCommandHandler(dbContext);
        var result = await handler.Handle(CreateRequest(reservation.Id, driverId), CancellationToken.None);

        Assert.Equal(UpdateReservationResult.CarNotFound, result);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public async Task Handle_ReturnsNoSeatsAvailable_WhenAllCarSeatsAreOccupied()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driverId = Guid.NewGuid();
        var (route, reservationToAccept) =
            await SeedReservationAsync(dbContext, driverId, seats: 1);
        var acceptedReservation = CreateReservation(route, Guid.NewGuid(), ReservationStatus.Accepted);
        dbContext.Add(acceptedReservation);
        await dbContext.SaveChangesAsync();

        var handler = new UpdateReservationCommandHandler(dbContext);
        var result = await handler.Handle(CreateRequest(reservationToAccept.Id, driverId), CancellationToken.None);

        Assert.Equal(UpdateReservationResult.NoSeatsAvailable, result);
        Assert.Equal(ReservationStatus.Pending, reservationToAccept.Status);
    }

    [Fact]
    public async Task Handle_UpdatesReservation_WhenSeatIsAvailable()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driverId = Guid.NewGuid();
        var (route, reservation) = await SeedReservationAsync(dbContext, driverId, seats: 2);
        var pickup = CreatePoint(10, 20);
        var dropOff = CreatePoint(30, 40);

        var handler = new UpdateReservationCommandHandler(dbContext);
        var result = await handler.Handle(new UpdateReservationCommand
        {
            ReservationId = reservation.Id,
            DriverId = driverId,
            Status = ReservationStatus.Accepted,
            PickupPoint = pickup,
            DropOffPoint = dropOff
        }, CancellationToken.None);

        Assert.Equal(UpdateReservationResult.Updated, result);
        Assert.Equal(ReservationStatus.Accepted, reservation.Status);
        Assert.Equal(pickup, reservation.PickupPoint);
        Assert.Equal(dropOff, reservation.DropOffPoint);
    }

    private static async Task<(RouteEntity Route, ReservationEntity Reservation)> SeedReservationAsync(
        Eider_Rider.Persistence.EiderRiderDbContext dbContext,
        Guid driverId,
        int? seats = null)
    {
        var driver = new UserEntity { Id = driverId, UserName = "driver" };
        var passenger = new UserEntity { Id = Guid.NewGuid(), UserName = "passenger" };
        var route = CreateRoute(driver);
        var reservation = CreateReservation(route, passenger.Id);

        if (seats.HasValue)
        {
            var car = CreateCar(driverId, seats.Value, driver);
            driver.Car = car;
            dbContext.Add(car);
        }

        dbContext.AddRange(driver, passenger, route, reservation);
        await dbContext.SaveChangesAsync();
        return (route, reservation);
    }

    private static RouteEntity CreateRoute(UserEntity driver) => new()
    {
        Id = Guid.NewGuid(),
        StartAddressName = "Start",
        Start = CreatePoint(1, 2),
        EndAddressName = "End",
        End = CreatePoint(3, 4),
        Path = GeometryFactory.CreateLineString([new Coordinate(1, 2), new Coordinate(3, 4)]),
        DriverId = driver.Id,
        Driver = driver,
        DepartureTime = DateTimeOffset.UtcNow.AddHours(1),
        ArrivalTime = DateTimeOffset.UtcNow.AddHours(2)
    };

    private static ReservationEntity CreateReservation(
        RouteEntity route,
        Guid passengerId,
        ReservationStatus status = ReservationStatus.Pending) => new()
    {
        Id = Guid.NewGuid(),
        RouteId = route.Id,
        Route = route,
        PassengerId = passengerId,
        Status = status,
        PickupPoint = CreatePoint(5, 6),
        DropOffPoint = CreatePoint(7, 8)
    };

    private static CarEntity CreateCar(Guid driverId, int seats, UserEntity driver) => new()
    {
        Id = Guid.NewGuid(),
        DriverId = driverId,
        Driver = driver,
        Name = "Test car",
        Seats = seats,
        FuelConsumption = 6.5m,
        RegistrationNumber = "TEST-123"
    };

    private static UpdateReservationCommand CreateRequest(Guid reservationId, Guid driverId) => new()
    {
        ReservationId = reservationId,
        DriverId = driverId,
        Status = ReservationStatus.Accepted,
        PickupPoint = CreatePoint(10, 20),
        DropOffPoint = CreatePoint(30, 40)
    };

    private static Point CreatePoint(double x, double y) => GeometryFactory.CreatePoint(new Coordinate(x, y));
}
