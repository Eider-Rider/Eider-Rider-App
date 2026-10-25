using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Interceptors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eider_Rider.Persistence;

public static class ServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddSingleton<EntityBaseInterceptor>();

        services.AddDbContext<EiderRiderDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetRequiredService<EntityBaseInterceptor>());
            options.UseNpgsql(connectionString, o => o.UseNetTopologySuite());
        });

        services.AddIdentity<UserEntity, RoleEntity>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 6;
            })
            .AddRoles<RoleEntity>()
            .AddEntityFrameworkStores<EiderRiderDbContext>()
            .AddDefaultTokenProviders();

        return services;
    }
}