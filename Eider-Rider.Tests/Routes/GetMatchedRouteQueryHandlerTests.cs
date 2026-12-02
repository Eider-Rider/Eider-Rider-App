using Eider_Rider.Core.Routes.Abstractions;
using Eider_Rider.Core.Routes.Queries;
using Eider_Rider.Core.Routes.Results;
using Xunit;

namespace Eider_Rider.Tests.Routes;

public sealed class GetMatchedRouteQueryHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesQueryAndCancellationTokenToMatchingService()
    {
        var service = new FakeRouteMatchingService();
        var handler = new GetMatchedRouteQueryHandler(service);
        using var cancellationSource = new CancellationTokenSource();
        var query = new GetMatchedRouteQuery
        {
            Start = CoreTestData.Point(10, 20),
            End = CoreTestData.Point(30, 40),
            SearchRadiusMeters = 500,
            ArrivalTime = DateTimeOffset.UtcNow.AddHours(1)
        };

        var result = await handler.Handle(query, cancellationSource.Token);

        Assert.Same(service.Result, result);
        Assert.Same(query, service.Query);
        Assert.Equal(cancellationSource.Token, service.CancellationToken);
    }

    private sealed class FakeRouteMatchingService : IRouteMatchingService
    {
        public RouteDto? Result { get; } = new()
        {
            Id = Guid.NewGuid(),
            StartAddressName = "Start",
            StartLongitude = 10,
            StartLatitude = 20,
            EndAddressName = "End",
            EndLongitude = 30,
            EndLatitude = 40,
            Distance = 10,
            DepartureTime = DateTimeOffset.UtcNow,
            ArrivalTime = DateTimeOffset.UtcNow.AddHours(1)
        };

        public GetMatchedRouteQuery? Query { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<RouteDto?> MatchRoute(GetMatchedRouteQuery query, CancellationToken ct)
        {
            Query = query;
            CancellationToken = ct;
            return Task.FromResult(Result);
        }
    }
}
