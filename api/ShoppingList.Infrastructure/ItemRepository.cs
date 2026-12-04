using Microsoft.EntityFrameworkCore;
using ShoppingList.Application;
using ShoppingList.Domain;

namespace ShoppingList.Infrastructure;

public class ItemRepository(ShoppingListDbContext db) : IItemRepository
{
    public async Task<IReadOnlyList<Item>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Items.AsNoTracking().OrderBy(i => i.Name).ToListAsync(cancellationToken);

    public Task<Item?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task AddAsync(Item item, CancellationToken cancellationToken = default)
    {
        db.Items.Add(item);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Item item, CancellationToken cancellationToken = default)
    {
        db.Items.Update(item);        
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Items.Where(i => i.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<Item?> FindByNameAsync(string name, CancellationToken cancellationToken = default) 
        => db.Items.FirstOrDefaultAsync(p => p.Name == name, cancellationToken);
}
