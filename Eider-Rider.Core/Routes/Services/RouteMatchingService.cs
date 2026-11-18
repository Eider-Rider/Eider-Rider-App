using Eider_Rider.Core.Routes.Abstractions;
using Eider_Rider.Core.Routes.Queries;
using Eider_Rider.Core.Routes.Results;
using Eider_Rider.Persistence;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Services;

public class RouteMatchingService : IRouteMatchingService
{
    private static readonly GeometryFactory Wgs84 =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    private readonly EiderRiderDbContext _dbContext;

    public RouteMatchingService(EiderRiderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RouteDto?> MatchRoute(GetMatchedRouteQuery query, CancellationToken ct)
    {
        var start = Wgs84.CreatePoint(new Coordinate(query.Start.X, query.Start.Y));
        var end = Wgs84.CreatePoint(new Coordinate(query.End.X, query.End.Y));
        var now = DateTimeOffset.UtcNow;


        var candidateIds = await _dbContext.Routes
            .AsNoTracking()
            .Where(r => r.DepartureTime > now)
            .Where(r => r.ArrivalTime < query.ArrivalTime)
            .Where(r => EF.Functions.IsWithinDistance(r.Start, start, query.SearchRadiusMeters, true))
            .Where(r => EF.Functions.IsWithinDistance(r.End, end, query.SearchRadiusMeters, true))
            .Where(r => _dbContext.Cars.Any(car =>
                car.DriverId == r.DriverId &&
                car.Seats > _dbContext.Reservations.Count(x =>
                    x.RouteId == r.Id && x.Status == ReservationStatus.Accepted)))
            .OrderBy(r => EF.Functions.Distance(r.Start, start, true)
                          + EF.Functions.Distance(r.End, end, true))
            .Select(r => r.Id)
            .ToArrayAsync(ct);

        if (candidateIds.Length == 0)
        {
            return null;
        }


        var best = await _dbContext.Database
            .SqlQuery<RouteDistance>($"""
                WITH vertices AS (
                    SELECT source AS id, ST_SetSRID(ST_MakePoint(x1, y1), 4326) AS geom
                    FROM public.ds_2po_4pgr
                    UNION
                    SELECT target AS id, ST_SetSRID(ST_MakePoint(x2, y2), 4326) AS geom
                    FROM public.ds_2po_4pgr
                ),
                q AS (
                    SELECT
                        (SELECT id::bigint FROM vertices
                         ORDER BY geom <-> ST_SetSRID(ST_MakePoint({start.X}, {start.Y}), 4326)
                         LIMIT 1) AS start_vid,
                        (SELECT id::bigint FROM vertices
                         ORDER BY geom <-> ST_SetSRID(ST_MakePoint({end.X}, {end.Y}), 4326)
                         LIMIT 1) AS end_vid
                ),
                candidates AS (
                    SELECT route."Id" AS route_id,
                           route_start.id::bigint AS route_start_vid,
                           route_end.id::bigint AS route_end_vid
                    FROM "Routes" route
                     CROSS JOIN LATERAL (
                         SELECT id FROM vertices
                         ORDER BY geom <-> ST_SetSRID(route."Start", 4326)
                         LIMIT 1) route_start
                     CROSS JOIN LATERAL (
                         SELECT id FROM vertices
                         ORDER BY geom <-> ST_SetSRID(route."End", 4326)
                         LIMIT 1) route_end
                    WHERE route."Id" = ANY({candidateIds})
                ),
                 leg1 AS (
                     SELECT end_vid, agg_cost
                     FROM pgr_dijkstraCost(
                         'SELECT id, source, target, cost, reverse_cost FROM public.ds_2po_4pgr',
                         (SELECT start_vid FROM q),
                         (SELECT array_agg(DISTINCT route_start_vid) FROM candidates
                          WHERE route_start_vid <> (SELECT start_vid FROM q)),
                         directed := false)
                     UNION ALL
                     SELECT start_vid, 0::double precision
                     FROM q
                     WHERE EXISTS (
                         SELECT 1 FROM candidates
                         WHERE route_start_vid = q.start_vid)
                 ),
                 leg2 AS (
                     SELECT start_vid, agg_cost
                     FROM pgr_dijkstraCost(
                         'SELECT id, source, target, cost, reverse_cost FROM public.ds_2po_4pgr',
                         (SELECT array_agg(DISTINCT route_end_vid) FROM candidates
                          WHERE route_end_vid <> (SELECT end_vid FROM q)),
                         (SELECT end_vid FROM q),
                         directed := false)
                     UNION ALL
                     SELECT end_vid, 0::double precision
                     FROM q
                     WHERE EXISTS (
                         SELECT 1 FROM candidates
                         WHERE route_end_vid = q.end_vid)
                 )
                SELECT
                    c.route_id AS "RouteId",
                    l1.agg_cost + l2.agg_cost AS "TotalDistance"
                FROM candidates c
                 JOIN leg1 l1 ON l1.end_vid = c.route_start_vid
                 JOIN leg2 l2 ON l2.start_vid = c.route_end_vid
                ORDER BY "TotalDistance"
                LIMIT 1
                """)
            .FirstOrDefaultAsync(ct);

        if (best is null)
        {
            return null;
        }

        return await _dbContext.Routes
            .AsNoTracking()
            .Where(r => r.Id == best.RouteId)
            .Select(r => new RouteDto
            {
                Id = r.Id,
                StartAddressName = r.StartAddressName,
                StartLongitude = r.Start.X,
                StartLatitude = r.Start.Y,
                EndAddressName = r.EndAddressName,
                EndLongitude = r.End.X,
                EndLatitude = r.End.Y,
                Distance = r.Distance,
                DepartureTime = r.DepartureTime,
                ArrivalTime = r.ArrivalTime
            })
            .FirstOrDefaultAsync(ct);
    }

    private sealed record RouteDistance(Guid RouteId, double TotalDistance);
}