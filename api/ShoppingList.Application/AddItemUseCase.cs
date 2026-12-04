using ShoppingList.Domain;

namespace ShoppingList.Application;

public class AddItemUseCase(IItemRepository items)
{
    public async Task<Item> HandleAsync(string name, int quantity, CancellationToken cancellationToken = default)
    {
        var existing = await items.FindByNameAsync(name.Trim(), cancellationToken);
        if (existing is not null)
        {
            existing.Increase(quantity);          // domain enforces quantity >= 1
            await items.UpdateAsync(existing, cancellationToken);
            return existing;
        }

        var item = Item.Create(name, quantity);   // domain enforces name + quantity invariants
        await items.AddAsync(item, cancellationToken);
        return item;
    }
}