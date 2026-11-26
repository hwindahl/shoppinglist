using Microsoft.AspNetCore.Identity;

namespace ShoppingList.Api;

public static class SeedUsersAndRoles
{
    private const string AdminRole = "Admin";
    private const string AdminEmail = "admin@example.com";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SeedUsersAndRoles));

        if (!await roles.RoleExistsAsync(AdminRole))
        {
            await roles.CreateAsync(new IdentityRole(AdminRole));
        }

        if (await users.FindByEmailAsync(AdminEmail) is not null)
        {
            return;
        }

        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminPassword is not configured; skipping creation of {Email}.", AdminEmail);
            return;
        }

        var admin = new IdentityUser { UserName = AdminEmail, Email = AdminEmail, EmailConfirmed = true };
        var result = await users.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not seed {AdminEmail}: " + string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(admin, AdminRole);
    }
}
