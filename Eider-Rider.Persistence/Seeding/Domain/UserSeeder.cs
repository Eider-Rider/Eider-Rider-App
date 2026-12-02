using Bogus;
using Eider_Rider.Persistence.Domain.Users;
using Eider_Rider.Persistence.Enums;
using Eider_Rider.Persistence.Seeding.Consts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eider_Rider.Persistence.Seeding.Domain;

public class UserSeeder
{
    public static async ValueTask SeedUsersAsync(EiderRiderDbContext context, UserManager<UserEntity> userManager)
    {
        var existingAdmin = await userManager.FindByEmailAsync(AdminConsts.AdminEmail);
        
        var existingUserCount = await context.Users.AsNoTracking().CountAsync();

        if (existingAdmin == null)
        {
            var admin = new UserEntity
            {
                UserName = AdminConsts.AdminUserName,
                Email = AdminConsts.AdminEmail,
                EmailConfirmed = true,
                PhoneNumber = "111222333"
            };
            
            var result = await userManager.CreateAsync(admin, AdminConsts.AdminPassword);

            if (result.Succeeded)
            {
                var userFromDb = await userManager.FindByEmailAsync(admin.Email);
                if (userFromDb != null)
                {
                    await userManager.AddToRoleAsync(userFromDb, "Admin");
                    await userManager.AddToRoleAsync(userFromDb, "Passenger");
                    await userManager.AddToRoleAsync(userFromDb, "Driver");
                }
            }
        }

        if (existingUserCount <= 1)
        {
            var faker = new Faker<UserEntity>("pl");
            
            faker.RuleFor(x => x.UserName, f => f.Internet.UserName());
            faker.RuleFor(x => x.Email, f => f.Internet.Email());
            faker.RuleFor(x => x.EmailConfirmed, f => true);
            faker.RuleFor(x => x.PhoneNumber, f => f.Phone.PhoneNumber());

            var users = faker.Generate(50);

            foreach (var user in users)
            {
                var result = await userManager.CreateAsync(user, UserConsts.UserPassword);

                if (result.Succeeded)
                {
                    var userFromDb = await userManager.FindByEmailAsync(user.Email);
                    if (userFromDb != null)
                    {
                        var role = Random.Shared.Next(2) == 0 ? "Driver" : "Passenger";
                        await userManager.AddToRoleAsync(userFromDb, role);
                    }
                }
            }
        }
    }
}