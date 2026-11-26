using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace ShoppingList.Api;

/// <summary>
/// Cookie-based login/logout. Replaces MapIdentityApi so that only the endpoints
/// the app needs are exposed – in particular there is no public /register.
/// Users are created by <see cref="DevelopmentUsersAndRoles"/> (or an admin, later).
/// </summary>
public static class AuthEndpoints
{
    public const string LoginRateLimitPolicy = "login";

    public record LoginRequest(string Email, string Password);

    public static IServiceCollection AddLoginRateLimiting(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // At most 5 login attempts per minute per client IP (configurable via
            // RateLimiting:Login:PermitLimit, e.g. raised in integration tests). This
            // complements Identity's per-account lockout, which doesn't stop one client
            // from trying a password against many accounts.
            // Note: behind a reverse proxy, configure ForwardedHeaders so that
            // RemoteIpAddress is the real client and not the proxy.
            options.AddPolicy(LoginRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = httpContext.RequestServices.GetRequiredService<IConfiguration>()
                            .GetValue("RateLimiting:Login:PermitLimit", 5),
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));

            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }
                return ValueTask.CompletedTask;
            };
        });
    }

    /// <summary>
    /// Validates the auth cookie's security stamp against the database on every request
    /// (default: every 30 minutes), so a logout takes effect immediately for all copies
    /// of the user's cookies. Costs one user lookup per authenticated request.
    /// </summary>
    public static IServiceCollection AddLogoutInvalidatesSessions(this IServiceCollection services)
    {
        return services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);
    }

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/login", Login).RequireRateLimiting(LoginRateLimitPolicy);
        auth.MapPost("/logout", Logout).RequireAuthorization();
        auth.MapGet("/me", Me).RequireAuthorization();

        return app;
    }

    private static async Task<Results<Ok, ValidationProblem, ProblemHttpResult>> Login(
        LoginRequest request, SignInManager<IdentityUser> signInManager)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["Email and password are required."],
            });
        }

        // Signs in with the Identity application cookie. lockoutOnFailure locks the
        // account for 5 minutes after 5 failed attempts (Identity defaults).
        var result = await signInManager.PasswordSignInAsync(
            request.Email.Trim(), request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return TypedResults.Ok();
        }

        return TypedResults.Problem(
            result.IsLockedOut ? "LockedOut" : "Failed",
            statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<NoContent> Logout(
        ClaimsPrincipal principal, SignInManager<IdentityUser> signInManager)
    {
        // Changing the security stamp invalidates every cookie issued to this user
        // (including copies of the current one), since cookies are validated against
        // the stamp on each request (see AddLogoutInvalidatesSessions). SignOutAsync
        // alone only asks the browser to delete its cookie.
        var user = await signInManager.UserManager.GetUserAsync(principal);
        if (user is not null)
        {
            await signInManager.UserManager.UpdateSecurityStampAsync(user);
        }

        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static object Me(ClaimsPrincipal user) => new
    {
        Email = user.Identity!.Name,
        Roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray(),
    };
}
