using Eider_Rider.Persistence.Domain.Cars;
using Eider_Rider.Persistence.Domain.Reservations;
using Eider_Rider.Persistence.Domain.Routes;
using Eider_Rider.Persistence.Domain.Users;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


namespace Eider_Rider.Persistence;

public class EiderRiderDbContext : IdentityDbContext<UserEntity, RoleEntity, Guid>
{
    public EiderRiderDbContext()
    {
    }

    public EiderRiderDbContext(DbContextOptions<EiderRiderDbContext> options) : base(options)
    {
    }
    
    public virtual DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    public virtual DbSet<RouteEntity> Routes => Set<RouteEntity>();
    public virtual DbSet<ReservationEntity> Reservations => Set<ReservationEntity>();
    public virtual DbSet<CarEntity> Cars => Set<CarEntity>();
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(EiderRiderDbContext).Assembly);
        
        builder.Ignore(typeof(IdentityPasskeyData));

        builder.HasPostgresExtension("postgis");
        builder.HasPostgresExtension("pgrouting");
        
        base.OnModelCreating(builder);
    }
}