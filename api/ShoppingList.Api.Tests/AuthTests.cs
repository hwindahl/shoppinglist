using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ShoppingList.Api.Tests;

/// <summary>
/// The /auth endpoints: login, logout, /me, account lockout, login rate limiting,
/// and that Identity's other endpoints (like public registration) are not exposed.
/// </summary>
/// <remarks>
/// Tests that log in with a wrong password use their own fresh user. Failed logins
/// count towards the account lockout, so using the shared seeded users here could
/// lock them and break other tests.
/// </remarks>
public class AuthTests
{
    private record MeResponse(string Email, string[] Roles);

    // ---- Login -------------------------------------------------------------

    [Test]
    public async Task Login_with_correct_credentials_signs_in_with_a_cookie()
    {
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Headers.TryGetValues("Set-Cookie", out var cookies), Is.True);
        Assert.That(cookies!.Single(), Does.Contain("httponly").IgnoreCase.And.Contain("samesite=lax").IgnoreCase);
        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Login_trims_the_email()
    {
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/auth/login", new { email = $"  {user.Email}  ", user.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Login_with_wrong_password_gives_401_and_no_cookie()
    {
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, password = "Wrong_Passw0rd!" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ProblemDetailAsync(response), Is.EqualTo("Failed"));
        Assert.That(response.Headers.Contains("Set-Cookie"), Is.False);
        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_with_unknown_email_looks_the_same_as_a_wrong_password()
    {
        // Identical responses mean the endpoint can't be used to find out which emails have accounts.
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/auth/login",
            new { email = $"nobody-{Guid.NewGuid()}@example.com", password = "Wrong_Passw0rd!" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ProblemDetailAsync(response), Is.EqualTo("Failed"));
    }

    [TestCase("""{}""", TestName = "Login_with_empty_object_gives_400")]
    [TestCase("""{ "email": "", "password": "x" }""", TestName = "Login_with_empty_email_gives_400")]
    [TestCase("""{ "email": "   ", "password": "x" }""", TestName = "Login_with_whitespace_email_gives_400")]
    [TestCase("""{ "email": "user@example.com" }""", TestName = "Login_without_password_gives_400")]
    [TestCase("""{ "email": "user@example.com", "password": "" }""", TestName = "Login_with_empty_password_gives_400")]
    [TestCase("", TestName = "Login_without_body_gives_400")]
    public async Task Login_with_missing_credentials_gives_400(string json)
    {
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsync("/auth/login", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // ---- Lockout -----------------------------------------------------------

    [Test]
    public async Task Account_is_locked_after_5_failed_logins_even_for_the_correct_password()
    {
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/auth/login", new { user.Email, password = "Wrong_Passw0rd!" });
        }
        var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ProblemDetailAsync(response), Is.EqualTo("LockedOut"));
    }

    [Test]
    public async Task Four_failed_logins_do_not_lock_the_account()
    {
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        for (var i = 0; i < 4; i++)
        {
            await client.PostAsJsonAsync("/auth/login", new { user.Email, password = "Wrong_Passw0rd!" });
        }
        var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    // ---- Rate limiting -----------------------------------------------------

    [Test]
    public async Task Sixth_login_attempt_within_a_minute_gives_429_even_with_correct_credentials()
    {
        // A separate API instance that uses the API's own default limit (5 logins per minute):
        // setting the key to null removes the raised limit from the shared test settings.
        // It inherits everything else (database, seed passwords) and has its own rate
        // limiter state, so it doesn't affect other tests.
        await using var api = TestEnvironment.Api.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["RateLimiting:Login:PermitLimit"] = null })));
        var client = api.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var attempt = await client.PostAsJsonAsync("/auth/login",
                new { email = $"nobody-{Guid.NewGuid()}@example.com", password = "x" });
            Assert.That(attempt.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), $"attempt {i + 1}");
        }
        var response = await client.PostAsJsonAsync("/auth/login",
            new { TestUsers.User.Email, TestUsers.User.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(response.Headers.RetryAfter?.Delta, Is.Not.Null.And.GreaterThan(TimeSpan.Zero));
    }

    // ---- Logout ------------------------------------------------------------

    [Test]
    public async Task Logout_ends_the_session()
    {
        // Own user: logout invalidates all of a user's sessions, so logging out a shared
        // seeded user could end sessions in other tests.
        var client = await TestEnvironment.Api.CreateClientAsync(await CreateUserAsync());

        var response = await client.PostAsync("/auth/logout", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await client.GetAsync("/items")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Session_cookie_is_rejected_after_logout_even_if_it_was_copied()
    {
        // Simulates a stolen or copied cookie: the client keeps the raw cookie and
        // sends it again after logging out. Logout must invalidate it on the server,
        // not just ask the browser to delete it. That happens at the cookie's next
        // security stamp validation, so this API instance gets a clock the test can
        // move forward instead of waiting for the validation interval.
        var clock = new AdjustableClock();
        await using var api = CreateApiWithClock(clock);
        var user = await CreateUserAsync();
        var client = api.CreateClient(new() { HandleCookies = false });
        var login = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });
        var sessionCookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        Assert.That((await client.SendAsync(WithCookie(HttpMethod.Get, "/auth/me", sessionCookie))).StatusCode,
            Is.EqualTo(HttpStatusCode.OK), "The cookie should work before logout.");

        var logout = await client.SendAsync(WithCookie(HttpMethod.Post, "/auth/logout", sessionCookie));
        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Known trade-off: until the next validation, the copied cookie still works.
        Assert.That((await client.SendAsync(WithCookie(HttpMethod.Get, "/auth/me", sessionCookie))).StatusCode,
            Is.EqualTo(HttpStatusCode.OK), "The cookie is only re-validated after the interval.");

        clock.Advance(AuthEndpoints.SecurityStampValidationInterval + TimeSpan.FromSeconds(1));

        Assert.That((await client.SendAsync(WithCookie(HttpMethod.Get, "/auth/me", sessionCookie))).StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized), "The copied cookie must not work after logout.");
    }

    // ---- Session lifetime --------------------------------------------------

    /// <summary>
    /// How long a session may be idle before the user has to log in again. Only used by
    /// these tests; the API decides the actual value (Identity's default is 14 days).
    /// </summary>
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    [Test]
    public async Task Login_cookie_is_a_session_cookie_that_ends_when_the_browser_closes()
    {
        // A cookie without Expires or Max-Age is deleted by the browser when it closes,
        // so the next person on a shared computer isn't logged in as this user.
        var user = await CreateUserAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.Not.Contain("expires=").IgnoreCase.And.Not.Contain("max-age=").IgnoreCase);
    }

    [Test]
    public async Task Session_ends_after_being_idle_longer_than_the_idle_timeout()
    {
        var clock = new AdjustableClock();
        await using var api = CreateApiWithClock(clock);
        var user = await CreateUserAsync();
        var client = api.CreateClient();
        await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });
        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        clock.Advance(IdleTimeout + TimeSpan.FromMinutes(1));

        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized),
            "The session should have ended after being idle.");
    }

    [Test]
    public async Task Session_stays_alive_while_the_user_is_active()
    {
        // Sliding expiration: requests renew the cookie, so an active user is never
        // logged out by the idle timeout, even long after the timeout has passed in total.
        var clock = new AdjustableClock();
        await using var api = CreateApiWithClock(clock);
        var user = await CreateUserAsync();
        var client = api.CreateClient();
        await client.PostAsJsonAsync("/auth/login", new { user.Email, user.Password });

        var step = IdleTimeout * 2 / 3;
        for (var elapsed = step; elapsed <= IdleTimeout * 4; elapsed += step)
        {
            clock.Advance(step);
            Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"The session should still be active after {elapsed.TotalMinutes} minutes of activity.");
        }
    }

    [Test]
    public async Task Logout_when_not_logged_in_gives_401()
    {
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.PostAsync("/auth/logout", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // ---- /auth/me ----------------------------------------------------------

    [Test]
    public async Task Me_returns_the_admin_with_the_admin_role()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var me = await client.GetFromJsonAsync<MeResponse>("/auth/me");

        Assert.That(me!.Email, Is.EqualTo(TestUsers.Admin.Email));
        Assert.That(me.Roles, Is.EqualTo(new[] { "Admin" }));
    }

    [Test]
    public async Task Me_returns_a_regular_user_without_roles()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);

        var me = await client.GetFromJsonAsync<MeResponse>("/auth/me");

        Assert.That(me!.Email, Is.EqualTo(TestUsers.User.Email));
        Assert.That(me.Roles, Is.Empty);
    }

    [Test]
    public async Task Me_when_not_logged_in_gives_401()
    {
        var client = await TestEnvironment.Api.CreateClientAsync();

        Assert.That((await client.GetAsync("/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // ---- Endpoints that must not exist --------------------------------------

    [TestCase("POST", "/auth/register")]
    [TestCase("POST", "/auth/refresh")]
    [TestCase("GET", "/auth/confirmEmail")]
    [TestCase("POST", "/auth/resendConfirmationEmail")]
    [TestCase("POST", "/auth/forgotPassword")]
    [TestCase("POST", "/auth/resetPassword")]
    [TestCase("POST", "/auth/manage/2fa")]
    [TestCase("GET", "/auth/manage/info")]
    [TestCase("POST", "/auth/manage/info")]
    public async Task Removed_identity_endpoint_gives_404(string method, string url)
    {
        // Logged in as admin, so a 404 can't be an authorization response in disguise.
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = method == "POST" ? JsonContent.Create(new { }) : null,
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Public_registration_does_not_create_a_user()
    {
        var client = await TestEnvironment.Api.CreateClientAsync();
        var email = $"stranger-{Guid.NewGuid()}@example.com";

        await client.PostAsJsonAsync("/auth/register", new { email, password = "Str4nger_Passw0rd!" });

        using var scope = TestEnvironment.Api.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        Assert.That(await users.FindByEmailAsync(email), Is.Null);
    }

    // ---- Helpers -----------------------------------------------------------

    /// <summary>
    /// Creates a new user without roles directly through Identity (there is no
    /// registration endpoint), for tests that need a user of their own.
    /// </summary>
    private static async Task<TestUser> CreateUserAsync()
    {
        var user = new TestUser($"auth-test-{Guid.NewGuid()}@example.com", "Auth_Test_Passw0rd!");

        using var scope = TestEnvironment.Api.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var result = await users.CreateAsync(
            new IdentityUser { UserName = user.Email, Email = user.Email, EmailConfirmed = true }, user.Password);
        Assert.That(result.Succeeded, Is.True, string.Join(", ", result.Errors.Select(e => e.Description)));

        return user;
    }

    /// <summary>
    /// A separate API instance where the auth cookie's expiry and its security stamp
    /// validation use <paramref name="clock"/>, so tests can move time forward instead of waiting.
    /// </summary>
    private static WebApplicationFactory<Program> CreateApiWithClock(TimeProvider clock) =>
        TestEnvironment.Api.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.Configure<SecurityStampValidatorOptions>(options => options.TimeProvider = clock);
            services.Configure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme,
                options => options.TimeProvider = clock);
        }));

    /// <summary>The system clock plus an offset that a test can move forward.</summary>
    private sealed class AdjustableClock : TimeProvider
    {
        private TimeSpan _offset;

        public void Advance(TimeSpan by) => _offset += by;

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;
    }

    private static HttpRequestMessage WithCookie(HttpMethod method, string url, string cookie)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", cookie);
        return request;
    }

    /// <summary>The "detail" field of a problem details response.</summary>
    private static async Task<string?> ProblemDetailAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
    }
}
