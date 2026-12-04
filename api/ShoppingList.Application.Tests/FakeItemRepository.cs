using ShoppingList.Domain;

namespace ShoppingList.Application.Tests;

/// <summary>
/// An in-memory stand-in for the real EF repository, so use-case tests need no database.
/// It mimics the port's documented contract — in particular, FindByNameAsync matches
/// case-insensitively, just like the SQL Server implementation.
/// </summary>
internal sealed class FakeItemRepository : IItemRepository
{
    private readonly List<Item> _items = [];

    public IReadOnlyList<Item> Items => _items;

    public Task<IReadOnlyList<Item>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Item>>(_items);

    public Task<Item?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.FirstOrDefault(i => i.Id == id));

    public Task<Item?> FindByNameAsync(string name, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task AddAsync(Item item, CancellationToken cancellationToken = default)
    {
        _items.Add(item);
        return Task.CompletedTask;
    }

    // The use case mutates the item it got from FindByNameAsync (same reference), so the
    // change is already visible here; a real database would persist it on this call.
    public Task UpdateAsync(Item item, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.RemoveAll(i => i.Id == id) > 0);
}
