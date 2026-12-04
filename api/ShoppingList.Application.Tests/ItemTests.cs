using ShoppingList.Domain;

namespace ShoppingList.Application.Tests;

public class ItemTests
{
    [Test]
    public void Create_trims_the_name()
    {
        Assert.That(Item.Create("  Milk  ", 1).Name, Is.EqualTo("Milk"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_rejects_a_blank_name(string name)
    {
        Assert.Throws<DomainException>(() => Item.Create(name, 1));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Create_rejects_quantity_below_one(int quantity)
    {
        Assert.Throws<DomainException>(() => Item.Create("Milk", quantity));
    }

    [Test]
    public void Increase_adds_to_the_quantity()
    {
        var item = Item.Create("Milk", 2);
        item.Increase(3);
        Assert.That(item.Quantity, Is.EqualTo(5));
    }

    [Test]
    public void ChangeQuantity_rejects_below_one()
    {
        var item = Item.Create("Milk", 2);
        Assert.Throws<DomainException>(() => item.ChangeQuantity(0));
    }
}
