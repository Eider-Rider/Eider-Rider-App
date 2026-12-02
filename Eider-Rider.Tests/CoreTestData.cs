using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Routes;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Tests;

internal static class CoreTestData
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    public static Point Point(double longitude = 1, double latitude = 2) =>
        GeometryFactory.CreatePoint(new Coordinate(longitude, latitude));

    public static UserEntity User(string? name = null) => new()
    {
        Id = Guid.NewGuid(),
        UserName = name ?? Guid.NewGuid().ToString(),
        Email = "user@example.test",
        PhoneNumber = "123456789"
    };

    public static RouteEntity Route(UserEntity driver, DateTimeOffset? departureTime = null) => new()
    {
        Id = Guid.NewGuid(),
        DriverId = driver.Id,
        Driver = driver,
        StartAddressName = "Start",
        Start = Point(10, 20),
        EndAddressName = "End",
        End = Point(30, 40),
        Path = GeometryFactory.CreateLineString([new Coordinate(10, 20), new Coordinate(30, 40)]),
        Distance = 25.5,
        DepartureTime = departureTime ?? DateTimeOffset.UtcNow.AddHours(1),
        ArrivalTime = (departureTime ?? DateTimeOffset.UtcNow.AddHours(1)).AddHours(1)
    };

    public static ReservationEntity Reservation(
        RouteEntity route,
        UserEntity passenger,
        ReservationStatus status = ReservationStatus.Pending) => new()
    {
        Id = Guid.NewGuid(),
        RouteId = route.Id,
        Route = route,
        PassengerId = passenger.Id,
        Passenger = passenger,
        Status = status,
        PickupPoint = Point(11, 21),
        DropOffPoint = Point(29, 39)
    };

    public static CarEntity Car(UserEntity driver, int seats = 3) => new()
    {
        Id = Guid.NewGuid(),
        DriverId = driver.Id,
        Driver = driver,
        Name = "Test car",
        Seats = seats,
        FuelConsumption = 6.5m,
        RegistrationNumber = "TEST-123"
    };
}
