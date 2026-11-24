using Microsoft.EntityFrameworkCore;
using ShoppingList.Api.Models;

namespace ShoppingList.Api.Data;

public class ItemRepository(ShoppingListDbContext db) : IItemRepository
{
    public async Task<IReadOnlyList<Item>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Items.AsNoTracking().OrderBy(i => i.Name).ToListAsync(cancellationToken);

    public Task<Item?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<Item> AddAsync(string name, int quantity, CancellationToken cancellationToken = default)
    {
        var item = new Item { Id = Guid.NewGuid(), Name = name, Quantity = quantity };
        db.Items.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<Item?> UpdateAsync(Guid id, string name, int quantity, CancellationToken cancellationToken = default)
    {
        var item = await db.Items.FindAsync([id], cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.Name = name;
        item.Quantity = quantity;
        await db.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.Items.Where(i => i.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
