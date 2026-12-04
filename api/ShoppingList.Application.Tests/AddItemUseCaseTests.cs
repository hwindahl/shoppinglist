using ShoppingList.Domain;

namespace ShoppingList.Application.Tests;

public class AddItemUseCaseTests
{
    [Test]
    public async Task Adds_a_new_item_when_the_name_is_not_in_the_list()
    {
        var repo = new FakeItemRepository();
        var sut = new AddItemUseCase(repo);

        var item = await sut.HandleAsync("Milk", 2);

        Assert.That(repo.Items, Has.Count.EqualTo(1));
        Assert.That(item.Name, Is.EqualTo("Milk"));
        Assert.That(item.Quantity, Is.EqualTo(2));
    }

    [Test]
    public async Task Adding_an_existing_name_merges_by_increasing_quantity()
    {
        var repo = new FakeItemRepository();
        var sut = new AddItemUseCase(repo);
        await sut.HandleAsync("Milk", 2);

        var merged = await sut.HandleAsync("Milk", 3);

        Assert.That(repo.Items, Has.Count.EqualTo(1), "should merge, not create a second item");
        Assert.That(merged.Quantity, Is.EqualTo(5));
    }

    [Test]
    public async Task Merge_matches_the_name_case_insensitively()
    {
        var repo = new FakeItemRepository();
        var sut = new AddItemUseCase(repo);
        await sut.HandleAsync("Milk", 2);

        var merged = await sut.HandleAsync("  milk  ", 3);   // different case + whitespace

        Assert.That(repo.Items, Has.Count.EqualTo(1));
        Assert.That(merged.Name, Is.EqualTo("Milk"), "keeps the original name");
        Assert.That(merged.Quantity, Is.EqualTo(5));
    }

    [Test]
    public void Adding_with_quantity_below_one_is_rejected()
    {
        var sut = new AddItemUseCase(new FakeItemRepository());

        Assert.ThrowsAsync<DomainException>(() => sut.HandleAsync("Milk", 0));
    }
}
