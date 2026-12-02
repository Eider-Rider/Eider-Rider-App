using Eider_Rider.Core.Common.Exceptions;
using Eider_Rider.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Core.Routes.Services;

public static class RouteCalculator
{
    public record RouteLengthCalculationRequest
    {
        public required Point Start { get; init; }
        public required Point End { get; init; }
    }
    
    public record CalculatedRoute
    {
        public required double Distance { get; init; }
        public required LineString Path { get; init; }
    }

    internal static async Task<CalculatedRoute> CalculateRouteAsync(
        EiderRiderDbContext dbContext,
        RouteLengthCalculationRequest request,
        CancellationToken ct)
    {
        var route = await dbContext.Database
            .SqlQuery<CalculatedRoute>($"""
                            WITH vertices AS (
                                SELECT source AS id,
                                       ST_SetSRID(ST_MakePoint(x1, y1), 4326) AS geom
                                FROM public.ds_2po_4pgr
                                UNION
                                SELECT target AS id,
                                       ST_SetSRID(ST_MakePoint(x2, y2), 4326) AS geom
                                FROM public.ds_2po_4pgr
                            ),
                            endpoints AS (
                                SELECT
                                    (SELECT id::bigint
                                     FROM vertices
                                     ORDER BY geom <-> ST_SetSRID(
                                         ST_MakePoint({request.Start.X}, {request.Start.Y}), 4326)
                                     LIMIT 1) AS start_vid,
                                    (SELECT id::bigint
                                     FROM vertices
                                     ORDER BY geom <-> ST_SetSRID(
                                         ST_MakePoint({request.End.X}, {request.End.Y}), 4326)
                                     LIMIT 1) AS end_vid
                            ),
                            edges AS (
                                SELECT
                                    path.seq,
                                    road.km,
                                    CASE
                                        WHEN path.node = road.source THEN road.geom_way
                                        ELSE ST_Reverse(road.geom_way)
                                    END AS geom
                                FROM endpoints
                                CROSS JOIN LATERAL pgr_dijkstra(
                                    'SELECT id, source, target, cost, reverse_cost
                                     FROM public.ds_2po_4pgr',
                                    endpoints.start_vid,
                                    endpoints.end_vid,
                                    directed := true
                                ) AS path
                                JOIN public.ds_2po_4pgr AS road ON road.id = path.edge
                            ),
                            numbered_edges AS (
                                SELECT *,
                                       row_number() OVER (ORDER BY seq) AS edge_number
                                FROM edges
                            ),
                            points AS (
                                SELECT
                                    edge.seq,
                                    point.path AS point_order,
                                    point.geom
                                FROM numbered_edges AS edge
                                CROSS JOIN LATERAL ST_DumpPoints(edge.geom) AS point
                                WHERE edge.edge_number = 1 OR point.path[1] > 1
                            )
                            SELECT
                                (SELECT SUM(km) FROM edges) AS "Distance",
                                (SELECT ST_MakeLine(geom ORDER BY seq, point_order)
                                 FROM points) AS "Path"
                            WHERE EXISTS (SELECT 1 FROM edges)
                """)
            .FirstOrDefaultAsync(ct);

        return route ?? throw new RouteCalculationException(
            "No path was found between the selected points.");
    }
}