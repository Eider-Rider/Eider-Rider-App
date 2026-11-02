using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Microsoft.AspNetCore.Identity;

namespace Eider_Rider.Persistence.Seeding.Domain;

public class RoleSeeder
{
    public static async ValueTask SeedRolesAsync(EiderRiderDbContext context, RoleManager<RoleEntity> roleManager)
    {
        foreach (var role in Enum.GetNames(typeof(RoleNames)))
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new RoleEntity
                {
                    Name = role
                });
            }
        }
    }
}