using Microsoft.AspNetCore.Identity;

namespace ShoppingList.Api;

public static class DevelopmentUsersAndRoles
{
    private const string AdminRole = "Admin";
    private const string AdminEmail = "admin@example.com";
    private const string UserEmail = "user@example.com";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DevelopmentUsersAndRoles));

        await SeedRolesAsync(roles);
        await SeedUserAsync(users, AdminEmail, configuration["Seed:AdminPassword"], AdminRole, logger);
        await SeedUserAsync(users, UserEmail, configuration["Seed:UserPassword"], role: null, logger);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roles)
    {
        if (!await roles.RoleExistsAsync(AdminRole))
        {
            EnsureSucceeded(await roles.CreateAsync(new IdentityRole(AdminRole)), $"role {AdminRole}");
        }
    }

    /// <summary>
    /// Creates the user if it doesn't exist. Skipped (with a warning) when no password
    /// is configured. <paramref name="role"/> is optional; null gives a regular user.
    /// </summary>
    private static async Task SeedUserAsync(
        UserManager<IdentityUser> users, string email, string? password, string? role, ILogger logger)
    {
        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No seed password configured; skipping creation of {Email}.", email);
            return;
        }

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        EnsureSucceeded(await users.CreateAsync(user, password), email);

        if (role is not null)
        {
            EnsureSucceeded(await users.AddToRoleAsync(user, role), $"{email} in role {role}");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string what)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not seed {what}: " + string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
