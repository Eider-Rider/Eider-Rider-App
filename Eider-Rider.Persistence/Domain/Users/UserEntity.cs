using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Routes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eider_Rider.Persistence.Domain.Users;

public class UserEntity : IdentityUser<Guid>
{
    public RefreshTokenEntity RefreshToken { get; set; }
    public ICollection<ReservationEntity> Reservations { get; set; } = [];
    public ICollection<RouteEntity> Routes { get; set; } = [];
    public CarEntity? Car { get; set; }
}

internal class UserEntityConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder.HasOne(x => x.RefreshToken);

        builder.HasOne(x => x.Car)
            .WithOne(x => x.Driver)
            .HasForeignKey<CarEntity>(x => x.DriverId);
    }
}
