using System.Net.Http.Json;
using ShoppingList.Api.Models;

namespace ShoppingList.Api.Tests;

/// <summary>The merge-on-duplicate business rule, end to end through the real API and database.</summary>
public class ItemMergeTests
{
    [Test]
    public async Task Posting_the_same_name_twice_merges_into_one_item_with_the_summed_quantity()
    {
        var admin = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var name = $"merge-{Guid.NewGuid()}";   // unique, so this test is independent

        var first = await (await admin.PostAsJsonAsync("/items", new { name, quantity = 2 }))
            .Content.ReadFromJsonAsync<ItemResponse>();
        var second = await (await admin.PostAsJsonAsync("/items", new { name = name.ToUpperInvariant(), quantity = 3 }))
            .Content.ReadFromJsonAsync<ItemResponse>();

        Assert.That(second!.Id, Is.EqualTo(first!.Id), "the duplicate should merge into the same item");
        Assert.That(second.Quantity, Is.EqualTo(5));

        var all = await admin.GetFromJsonAsync<ItemResponse[]>("/items");
        var matches = all!.Where(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.That(matches, Has.Count.EqualTo(1), "there must be exactly one row for the name");
        Assert.That(matches[0].Quantity, Is.EqualTo(5));
    }
}
