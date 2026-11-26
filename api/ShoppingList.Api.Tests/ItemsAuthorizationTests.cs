using System.Net;
using System.Net.Http.Json;

namespace ShoppingList.Api.Tests;

/// <summary>
/// Who may call which /items endpoint: anonymous users nothing, regular users
/// read-only, admins everything.
/// </summary>
public class ItemsAuthorizationTests
{
    private record ItemResponse(Guid Id, string Name, int Quantity);

    private static readonly object ValidBody = new { name = "Milk", quantity = 1 };

    // ---- Anonymous ---------------------------------------------------------

    [TestCase("GET", "/items")]
    [TestCase("GET", "/items/{id}")]
    [TestCase("POST", "/items")]
    [TestCase("PUT", "/items/{id}")]
    [TestCase("DELETE", "/items/{id}")]
    public async Task Anonymous_gets_401(string method, string url)
    {
        var item = await CreateItemAsAdminAsync();
        var client = await TestEnvironment.Api.CreateClientAsync();

        var response = await client.SendAsync(Request(method, url.Replace("{id}", item.Id.ToString())));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // ---- Regular user (no role) --------------------------------------------

    [Test]
    public async Task User_can_list_items()
    {
        var item = await CreateItemAsAdminAsync();
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);

        var items = await client.GetFromJsonAsync<List<ItemResponse>>("/items");

        Assert.That(items, Has.Some.EqualTo(item));
    }

    [Test]
    public async Task User_can_get_an_item()
    {
        var item = await CreateItemAsAdminAsync();
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);

        var fetched = await client.GetFromJsonAsync<ItemResponse>($"/items/{item.Id}");

        Assert.That(fetched, Is.EqualTo(item));
    }

    [Test]
    public async Task User_gets_403_on_create_and_nothing_is_created()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);
        var uniqueName = $"Created by user {Guid.NewGuid()}";

        var response = await client.PostAsJsonAsync("/items", new { name = uniqueName, quantity = 1 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var items = await client.GetFromJsonAsync<List<ItemResponse>>("/items");
        Assert.That(items!.Select(i => i.Name), Has.None.EqualTo(uniqueName));
    }

    [Test]
    public async Task User_gets_403_on_update_and_the_item_is_unchanged()
    {
        var item = await CreateItemAsAdminAsync();
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);

        var response = await client.PutAsJsonAsync($"/items/{item.Id}", new { name = "Changed", quantity = 99 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await client.GetFromJsonAsync<ItemResponse>($"/items/{item.Id}"), Is.EqualTo(item));
    }

    [Test]
    public async Task User_gets_403_on_delete_and_the_item_still_exists()
    {
        var item = await CreateItemAsAdminAsync();
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.User);

        var response = await client.DeleteAsync($"/items/{item.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await client.GetAsync($"/items/{item.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    // ---- Admin -------------------------------------------------------------

    [Test]
    public async Task Admin_can_create_read_update_and_delete()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var created = await client.PostAsJsonAsync("/items", ValidBody);
        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var item = (await created.Content.ReadFromJsonAsync<ItemResponse>())!;

        Assert.That((await client.GetAsync("/items")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await client.GetAsync($"/items/{item.Id}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var updated = await client.PutAsJsonAsync($"/items/{item.Id}", new { name = "Oat milk", quantity = 2 });
        Assert.That(updated.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var deleted = await client.DeleteAsync($"/items/{item.Id}");
        Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    // ---- Helpers -----------------------------------------------------------

    /// <summary>Each test creates its own item, so tests don't depend on each other.</summary>
    private static async Task<ItemResponse> CreateItemAsAdminAsync()
    {
        var admin = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var response = await admin.PostAsJsonAsync("/items", new { name = $"Item {Guid.NewGuid()}", quantity = 1 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ItemResponse>())!;
    }

    /// <summary>A request with a valid body for POST/PUT, so only authorization can fail.</summary>
    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url)
    {
        Content = method is "POST" or "PUT" ? JsonContent.Create(ValidBody) : null,
    };
}
