using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ShoppingList.Api;
using ShoppingList.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddDbContext<ShoppingListDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShoppingList")));
builder.Services.AddScoped<IItemRepository, ItemRepository>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// ASP.NET Core Identity
builder.Services.AddIdentityApiEndpoints<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ShoppingListDbContext>();
builder.Services.AddAuthorization();

var app = builder.Build();

// ASP.NET Core Identity
app.UseAuthentication();
app.UseAuthorization();
app.MapGroup("/auth").MapIdentityApi<IdentityUser>();
app.MapPost("/auth/logout", async (SignInManager<IdentityUser> signIn) =>
{
    await signIn.SignOutAsync();
    return Results.NoContent();
}).RequireAuthorization();
app.MapGet("/auth/me", (ClaimsPrincipal user) => new
{
    Email = user.Identity!.Name,
    Roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray(),
}).RequireAuthorization();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Create/upgrade the local database schema and seed users/roles on startup.
    using (var scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<ShoppingListDbContext>().Database.MigrateAsync();
        await SeedUsersAndRoles.SeedAsync(scope.ServiceProvider, app.Configuration);
    }

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.MapControllers();

await app.RunAsync();
