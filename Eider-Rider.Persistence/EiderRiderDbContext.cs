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
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(EiderRiderDbContext).Assembly);
        
        builder.Ignore(typeof(IdentityPasskeyData));

        builder.HasPostgresExtension("postgis");
        builder.HasPostgresExtension("pgrouting");
        
        base.OnModelCreating(builder);
    }
}