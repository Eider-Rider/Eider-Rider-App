using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Domain.Routes;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;

namespace Eider_Rider.Persistence.Domain.Reservations;

public class ReservationEntity : EntityBase
{
    public Guid Id { get; init; }
    public required Guid RouteId { get; init; }
    public RouteEntity Route { get; init; }
    public required Guid PassengerId { get; init; }
    public UserEntity Passenger { get; init; }
    public required ReservationStatus Status { get; set; }
    public required Point PickupPoint { get; set; }
    public required Point DropOffPoint { get; set; }
}

internal class ReservetionEntityConfiguration : IEntityTypeConfiguration<ReservationEntity>
{
    public void Configure(EntityTypeBuilder<ReservationEntity> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder
            .HasOne(x => x.Route)
            .WithMany(x => x.Reservations)
            .HasForeignKey(x => x.RouteId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder
            .HasOne(x  => x.Passenger)
            .WithMany(x => x.Reservations)
            .HasForeignKey(x => x.PassengerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}