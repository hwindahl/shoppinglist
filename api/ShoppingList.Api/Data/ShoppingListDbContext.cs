using Microsoft.EntityFrameworkCore;
using ShoppingList.Api.Models;

namespace ShoppingList.Api.Data;

public class ShoppingListDbContext(DbContextOptions<ShoppingListDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>(item =>
        {
            item.HasKey(i => i.Id);
            item.Property(i => i.Name).HasMaxLength(200).IsRequired();
        });
    }
}
