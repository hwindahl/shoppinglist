namespace ShoppingList.Api.Models;

public class Item
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public int Quantity { get; set; }
}
