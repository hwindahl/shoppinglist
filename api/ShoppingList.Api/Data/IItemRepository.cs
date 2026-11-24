using ShoppingList.Api.Models;

namespace ShoppingList.Api.Data;

public interface IItemRepository
{
    Task<IReadOnlyList<Item>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Item?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Item> AddAsync(string name, int quantity, CancellationToken cancellationToken = default);
    Task<Item?> UpdateAsync(Guid id, string name, int quantity, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
