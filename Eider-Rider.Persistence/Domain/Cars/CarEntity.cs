using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eider_Rider.Persistence.Domain.Cars;

public class CarEntity : EntityBase
{
    public Guid Id { get; init; }
    // Make and model:
    public required string Name { get; set; }
    public required int Seats { get; set; }
    public required decimal FuelConsumption { get; set; }
    public required string RegistrationNumber { get; set; }
    public required Guid DriverId { get; init; }
    public UserEntity Driver { get; init; }
}

internal class CarEntityConfiguration : IEntityTypeConfiguration<CarEntity>
{
    public void Configure(EntityTypeBuilder<CarEntity> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.HasOne(x => x.Driver)
            .WithOne(x => x.Car)
            .HasForeignKey<CarEntity>(x => x.DriverId);
    }
}
