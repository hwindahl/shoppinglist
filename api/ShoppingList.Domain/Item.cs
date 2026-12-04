namespace ShoppingList.Domain;

public class Item
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public int Quantity { get; private set; }

    private Item() => Name = null!;

    private Item(Guid id, string name, int quantity)
    {
        Id = id;
        Name = name;
        Quantity = quantity;
    }
    
    public static Item Create(string name, int quantity)
    {
        var normalized = NormalizeName(name);
        if (quantity < 1)
            throw new DomainException("Quantity must be at least 1.");
        return new Item(Guid.NewGuid(), normalized, quantity);
    }

    public void Increase(int by)
    {
        if (by < 1)
            throw new DomainException("Increase must be at least 1.");
        Quantity += by;
    }
    
    public void ChangeQuantity(int quantity)
    {
        if (quantity < 1)
            throw new DomainException("Quantity must be at least 1.");
        Quantity = quantity;
    }

    public void Rename(string name) => Name = NormalizeName(name);

    private static string NormalizeName(string name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
            throw new DomainException("Name is required.");
        if (trimmed.Length > 200)
            throw new DomainException("Name must be 200 characters or fewer.");
        return trimmed;
    }
}
