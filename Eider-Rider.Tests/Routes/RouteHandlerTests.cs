using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Core.Routes.Commands;
using Eider_Rider.Core.Routes.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Eider_Rider.Tests.Routes;

public sealed class RouteHandlerTests
{
    [Fact]
    public async Task GetAllRoutesByUserId_ReturnsOnlyDriversRoutesAsDtos()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var otherDriver = CoreTestData.User("other-driver");
        var route = CoreTestData.Route(driver);
        dbContext.AddRange(driver, otherDriver, route, CoreTestData.Route(otherDriver));
        await dbContext.SaveChangesAsync();

        var handler = new GetAllRoutesByUserIdQueryHandler(dbContext);
        var result = (await handler.Handle(new GetAllRoutesByUserIdQuery { DriverId = driver.Id },
            CancellationToken.None)).ToArray();

        var dto = Assert.Single(result);
        Assert.Equal(route.Id, dto.Id);
        Assert.Equal("Start", dto.StartAddressName);
        Assert.Equal(10, dto.StartLongitude);
        Assert.Equal(20, dto.StartLatitude);
        Assert.Equal("End", dto.EndAddressName);
        Assert.Equal(30, dto.EndLongitude);
        Assert.Equal(40, dto.EndLatitude);
        Assert.Equal(25.5, dto.Distance);
    }

    [Fact]
    public async Task GetRoutePath_ReturnsCoordinatesForRouteOwnedByDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var route = CoreTestData.Route(driver);
        dbContext.AddRange(driver, route);
        await dbContext.SaveChangesAsync();

        var handler = new GetRoutePathQueryHandler(dbContext);
        var result = await handler.Handle(new GetRoutePathQuery
        {
            RouteId = route.Id,
            DriverId = driver.Id
        }, CancellationToken.None);

        Assert.Equal(new[] { 10d, 20d }, result![0]);
        Assert.Equal(new[] { 30d, 40d }, result[1]);
    }

    [Fact]
    public async Task GetRoutePath_ThrowsWhenRouteIsMissingOrOwnedByAnotherDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new GetRoutePathQueryHandler(dbContext);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => handler.Handle(new GetRoutePathQuery
        {
            RouteId = Guid.NewGuid(),
            DriverId = Guid.NewGuid()
        }, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteRoute_RemovesRouteOnlyForItsDriver()
    {
        await using var dbContext = TestDbContextFactory.Create();
        var driver = CoreTestData.User("driver");
        var route = CoreTestData.Route(driver);
        dbContext.AddRange(driver, route);
        await dbContext.SaveChangesAsync();
        var handler = new DeleteRouteByIdCommandHandler(dbContext);

        var unauthorized = await handler.Handle(new DeleteRouteByIdCommand
        {
            RouteId = route.Id,
            DriverId = Guid.NewGuid()
        }, CancellationToken.None);
        var deleted = await handler.Handle(new DeleteRouteByIdCommand
        {
            RouteId = route.Id,
            DriverId = driver.Id
        }, CancellationToken.None);

        Assert.False(unauthorized);
        Assert.True(deleted);
        Assert.Empty(await dbContext.Routes.ToListAsync());
    }
}
