using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Persistence.Domain.Routes;

public class RouteEntity : EntityBase
{
    public Guid Id { get; init; }
    public required string StartAddressName { get; init; }
    public required Point Start { get; init; }
    public required string EndAddressName { get; init; }
    public required Point End { get; init; }
    public LineString Path { get; set; }
    public double Distance { get; set; }
    public DateTimeOffset ArrivalTime { get; set; }
    public DateTimeOffset DepartureTime { get; set; }
    public required Guid DriverId { get; init; }
    public UserEntity Driver { get; set; }
    public ICollection<ReservationEntity> Reservations { get; set; } = [];
}

internal class RouteEntityConfiguration : IEntityTypeConfiguration<RouteEntity>
{
    public void Configure(EntityTypeBuilder<RouteEntity> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.HasOne(x => x.Driver)
            .WithMany(x => x.Routes)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
