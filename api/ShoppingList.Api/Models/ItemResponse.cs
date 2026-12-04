using ShoppingList.Domain;

namespace ShoppingList.Api.Models;

public record ItemResponse(Guid Id, string Name, int Quantity)
{
    public static ItemResponse FromDomain(Item item) => new(item.Id, item.Name, item.Quantity);
}