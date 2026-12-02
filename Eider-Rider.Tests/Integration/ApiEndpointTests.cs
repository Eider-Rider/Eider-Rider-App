using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Eider_Rider.Core.Cars.Results;
using Eider_Rider.Core.Reservations.Results;
using Eider_Rider.Core.Users.Results;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Eider_Rider.Tests.Integration;

public sealed class ApiEndpointTests
{
    [Fact]
    public async Task ProtectedEndpoints_ChallengeAnonymousAndForbidWrongRole()
    {
        await using var factory = new ApiFactory();
        using var anonymous = factory.CreateClient();
        using var passenger = factory.CreateAuthenticatedClient(Guid.NewGuid(), "Passenger");
        using var driver = factory.CreateAuthenticatedClient(Guid.NewGuid(), "Driver");

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/car/")).StatusCode);
        anonymous.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/car/")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await passenger.GetAsync("/car/")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await driver.GetAsync("/reservations/mine")).StatusCode);
    }

    [Fact]
    public async Task CarEndpoints_CreateReadAndUpdateOnlyCurrentDriversCar()
    {
        await using var factory = new ApiFactory();
        var driver = CoreTestData.User("driver");
        var otherDriver = CoreTestData.User("other-driver");
        await SeedAsync(factory, db => db.AddRange(driver, otherDriver));
        using var client = factory.CreateAuthenticatedClient(driver.Id, "Driver");
        using var otherClient = factory.CreateAuthenticatedClient(otherDriver.Id, "Driver");

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/car/")).StatusCode);
        var created = await client.PostAsJsonAsync("/car/create", new
        {
            Name = "First car", Seats = 3, FuelConsumption = 6.5m, RegistrationNumber = "REG-1"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.NotEqual(Guid.Empty, await created.Content.ReadFromJsonAsync<Guid>());
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync("/car/")).StatusCode);

        var update = await client.PutAsJsonAsync("/car/update", new
        {
            Name = "Updated car", Seats = 4, FuelConsumption = 7.5m, RegistrationNumber = "REG-2"
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var car = await client.GetFromJsonAsync<CarDto>("/car/");
        Assert.NotNull(car);
        Assert.Equal("Updated car", car.Name);
        Assert.Equal(4, car.Seats);
        Assert.Equal(7.5m, car.FuelConsumption);
        Assert.Equal("REG-2", car.RegistrationNumber);
    }

    [Fact]
    public async Task CarCreate_RejectsMissingRequiredRequestFields()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateAuthenticatedClient(Guid.NewGuid(), "Driver");

        var response = await client.PostAsJsonAsync("/car/create", new { Name = "Incomplete" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reservations_CreateAcceptAndListWithPassengerPrivacy()
    {
        await using var factory = new ApiFactory();
        var driver = CoreTestData.User("driver");
        var passenger = CoreTestData.User("passenger");
        var otherPassenger = CoreTestData.User("other-passenger");
        var route = CoreTestData.Route(driver);
        await SeedAsync(factory, db => db.AddRange(driver, passenger, otherPassenger, route, CoreTestData.Car(driver, 1)));
        using var passengerClient = factory.CreateAuthenticatedClient(passenger.Id, "Passenger");
        using var otherClient = factory.CreateAuthenticatedClient(otherPassenger.Id, "Passenger");
        using var driverClient = factory.CreateAuthenticatedClient(driver.Id, "Driver");

        var created = await passengerClient.PostAsJsonAsync("/reservations/create", new
        {
            RouteId = route.Id, PickupLongitude = 11d, PickupLatitude = 21d,
            DropOffLongitude = 29d, DropOffLatitude = 39d
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var reservationId = await created.Content.ReadFromJsonAsync<Guid>();
        Assert.NotEqual(Guid.Empty, reservationId);

        var before = await passengerClient.GetFromJsonAsync<ReservationDto[]>("/reservations/mine");
        Assert.Equal(reservationId, Assert.Single(before!).ReservationId);
        Assert.Null(before![0].DriverPhoneNumber);
        Assert.Empty((await otherClient.GetFromJsonAsync<ReservationDto[]>("/reservations/mine"))!);

        var update = await driverClient.PostAsJsonAsync("/reservations/update", new
        {
            ReservationId = reservationId, PickupLongitude = 12d, PickupLatitude = 22d,
            DropOffLongitude = 28d, DropOffLatitude = 38d, Status = (int)ReservationStatus.Accepted
        });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var after = await passengerClient.GetFromJsonAsync<ReservationDto[]>("/reservations/mine");
        var reservation = Assert.Single(after!);
        Assert.Equal(ReservationStatus.Accepted, reservation.Status);
        Assert.Equal(driver.PhoneNumber, reservation.DriverPhoneNumber);
        Assert.Equal(12, reservation.PickupLongitude);
        Assert.Equal(22, reservation.PickupLatitude);
        var byRoute = await driverClient.GetFromJsonAsync<ReservationDto[]>($"/reservations/get/{route.Id}");
        Assert.Equal(reservationId, Assert.Single(byRoute!).ReservationId);
    }

    [Fact]
    public async Task ReservationUpdate_ValidatesStatusOwnershipAndSeatAvailability()
    {
        await using var factory = new ApiFactory();
        var driver = CoreTestData.User("driver");
        var otherDriver = CoreTestData.User("other-driver");
        var passenger = CoreTestData.User("passenger");
        var secondPassenger = CoreTestData.User("second-passenger");
        var route = CoreTestData.Route(driver);
        var accepted = CoreTestData.Reservation(route, passenger, ReservationStatus.Accepted);
        var pending = CoreTestData.Reservation(route, secondPassenger);
        await SeedAsync(factory, db => db.AddRange(driver, otherDriver, passenger, secondPassenger,
            route, CoreTestData.Car(driver, 1), accepted, pending));
        using var client = factory.CreateAuthenticatedClient(driver.Id, "Driver");
        using var otherClient = factory.CreateAuthenticatedClient(otherDriver.Id, "Driver");

        object Request(int status) => new
        {
            ReservationId = pending.Id, PickupLongitude = 1d, PickupLatitude = 2d,
            DropOffLongitude = 3d, DropOffLatitude = 4d, Status = status
        };
        var invalid = await client.PostAsJsonAsync("/reservations/update", Request(999));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var wrongDriver = await otherClient.PostAsJsonAsync("/reservations/update", Request(1));
        Assert.Equal(HttpStatusCode.NotFound, wrongDriver.StatusCode);
        var noSeats = await client.PostAsJsonAsync("/reservations/update", Request(1));
        Assert.Equal(HttpStatusCode.Conflict, noSeats.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EiderRiderDbContext>();
        Assert.Equal(ReservationStatus.Pending,
            (await db.Reservations.SingleAsync(x => x.Id == pending.Id)).Status);
    }

    [Fact]
    public async Task ReservationUpdate_ReturnsConflictWhenDriverHasNoCar()
    {
        await using var factory = new ApiFactory();
        var driver = CoreTestData.User("driver");
        var passenger = CoreTestData.User("passenger");
        var route = CoreTestData.Route(driver);
        var reservation = CoreTestData.Reservation(route, passenger);
        await SeedAsync(factory, db => db.AddRange(driver, passenger, route, reservation));
        using var client = factory.CreateAuthenticatedClient(driver.Id, "Driver");

        var response = await client.PostAsJsonAsync("/reservations/update", new
        {
            ReservationId = reservation.Id, PickupLongitude = 1d, PickupLatitude = 2d,
            DropOffLongitude = 3d, DropOffLatitude = 4d, Status = (int)ReservationStatus.Accepted
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Add a car before accepting reservations.", await response.Content.ReadFromJsonAsync<string>());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EiderRiderDbContext>();
        Assert.Equal(ReservationStatus.Pending, (await db.Reservations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Routes_CanOnlyBeDeletedByTheirDriver()
    {
        await using var factory = new ApiFactory();
        var driver = CoreTestData.User("driver");
        var otherDriver = CoreTestData.User("other-driver");
        var route = CoreTestData.Route(driver);
        await SeedAsync(factory, db => db.AddRange(driver, otherDriver, route));
        using var owner = factory.CreateAuthenticatedClient(driver.Id, "Driver");
        using var other = factory.CreateAuthenticatedClient(otherDriver.Id, "Driver");

        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/routes/cancel/{route.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/routes/cancel/{route.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync($"/routes/cancel/{route.Id}")).StatusCode);
    }

    [Fact]
    public async Task UserRegistrationAndLogin_ProduceUsableTokens()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<RoleEntity>>();
            var result = await roles.CreateAsync(new RoleEntity { Name = "Passenger" });
            Assert.True(result.Succeeded);
        }

        var registered = await client.PostAsJsonAsync("/users/register/user", new
        {
            Email = "passenger@example.test", Username = "passenger",
            Password = "Strong1!", PhoneNumber = "123456789"
        });
        Assert.Equal(HttpStatusCode.OK, registered.StatusCode);
        var tokens = await registered.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var profile = await client.GetFromJsonAsync<UserDto>("/users/");
        Assert.Equal("passenger", profile!.Username);
        Assert.Equal("passenger@example.test", profile.Email);

        var login = await client.PostAsJsonAsync("/users/login", new
        {
            Email = "passenger@example.test", Password = "Strong1!"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginTokens = await login.Content.ReadFromJsonAsync<TokenDto>();
        Assert.False(string.IsNullOrWhiteSpace(loginTokens?.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(loginTokens?.RefreshToken));
        var refreshed = await client.PostAsJsonAsync("/users/token/refresh", new
        {
            RefreshToken = loginTokens!.RefreshToken
        });
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var refreshedTokens = await refreshed.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(refreshedTokens);
        Assert.NotEqual(loginTokens.RefreshToken, refreshedTokens.RefreshToken);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", refreshedTokens.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/users/")).StatusCode);
    }

    private static async Task SeedAsync(ApiFactory factory, Action<EiderRiderDbContext> seed)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EiderRiderDbContext>();
        seed(db);
        await db.SaveChangesAsync();
    }
}
