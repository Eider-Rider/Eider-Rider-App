using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Seeding.Domain;
using Microsoft.AspNetCore.Identity;

namespace Eider_Rider.Persistence.Seeding;

public class AppSeeder
{
    public static async ValueTask SeedAsync(EiderRiderDbContext dbContext,
        UserManager<UserEntity> userManager, RoleManager<RoleEntity> roleManager)
    {
        await RoleSeeder.SeedRolesAsync(dbContext, roleManager);
        await UserSeeder.SeedUsersAsync(dbContext, userManager);
        await CarSeeder.SeedCarsAsync(dbContext);
        await RouteSeeder.SeedRoutesAsync(dbContext);
    }
}