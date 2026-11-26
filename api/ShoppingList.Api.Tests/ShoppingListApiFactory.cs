using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ShoppingList.Api.Tests;

/// <summary>
/// Runs the API in memory against the given (test container) database.
/// </summary>
public class ShoppingListApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development makes Program.cs migrate the database and seed the users on startup.
        builder.UseEnvironment("Development");

        // Added last, so these override appsettings and the developer's user secrets.
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:ShoppingList"] = connectionString,
            ["Seed:AdminPassword"] = TestUsers.Admin.Password,
            ["Seed:UserPassword"] = TestUsers.User.Password,
            // All test requests share one client "IP", so the normal limit of 5 logins
            // per minute would be used up after a few tests.
            ["RateLimiting:Login:PermitLimit"] = "1000",
            ["Logging:LogLevel:Default"] = "Warning",
        }));
    }

    /// <summary>
    /// Returns a client that keeps cookies, logged in as <paramref name="user"/>,
    /// or anonymous when <paramref name="user"/> is null.
    /// </summary>
    public async Task<HttpClient> CreateClientAsync(TestUser? user = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
            AllowAutoRedirect = false,
        });

        if (user is not null)
        {
            var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });
            response.EnsureSuccessStatusCode();
        }

        return client;
    }
}
