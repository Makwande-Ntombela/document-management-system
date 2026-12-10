using DocumentManagement.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace DocumentManagement.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var password = services.GetRequiredService<IConfiguration>()["Seed:Password"];

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                Check(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        foreach (var role in Roles.All)
        {
            var email = $"{role.ToLowerInvariant()}@dms.test";
            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = $"Test {role}"
                };

                Check(await userManager.CreateAsync(user, password));
            }

            if ((await userManager.GetRolesAsync(user)).Count == 0)
            {
                Check(await userManager.AddToRoleAsync(user, role));
            }
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
