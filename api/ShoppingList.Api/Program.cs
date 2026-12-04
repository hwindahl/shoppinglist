using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ShoppingList.Api;
using ShoppingList.Application;
using ShoppingList.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddDbContext<ShoppingListDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShoppingList")));
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<AddItemUseCase>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// ASP.NET Core Identity
builder.Services.AddIdentityApiEndpoints<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ShoppingListDbContext>();
builder.Services.AddAuthorization();
builder.Services.AddLoginRateLimiting();
builder.Services.AddLogoutInvalidatesSessions();
builder.Services.ConfigureApplicationCookie( p =>
{
   p.ExpireTimeSpan = TimeSpan.FromMinutes(30);
   p.SlidingExpiration = true; 
});

var app = builder.Build();

// ASP.NET Core Identity
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapAuthEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Create/upgrade the local database schema and seed users/roles on startup.
    using (var scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<ShoppingListDbContext>().Database.MigrateAsync();
        await DevelopmentUsersAndRoles.SeedAsync(scope.ServiceProvider, app.Configuration);
    }

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.MapControllers();

await app.RunAsync();
