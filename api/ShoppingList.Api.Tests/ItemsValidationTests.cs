using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace ShoppingList.Api.Tests;

/// <summary>
/// Input validation on /items (as admin, so authorization never gets in the way):
/// invalid bodies give 400, edge cases that are valid are accepted, and unknown ids give 404.
/// </summary>
public class ItemsValidationTests
{
    private record ItemResponse(Guid Id, string Name, int Quantity);

    /// <summary>An invalid JSON body and the field the 400 response must complain about.</summary>
    public record InvalidBody(string Description, string Json, string Field)
    {
        public override string ToString() => Description; // test name in the runner
    }

    private static readonly string Name200 = new('a', 200);
    private static readonly string Name201 = new('a', 201);

    public static IEnumerable<InvalidBody> InvalidBodies() =>
    [
        new("empty name", """{ "name": "", "quantity": 1 }""", "Name"),
        new("whitespace-only name", """{ "name": "   ", "quantity": 1 }""", "Name"),
        new("null name", """{ "name": null, "quantity": 1 }""", "Name"),
        new("missing name", """{ "quantity": 1 }""", "Name"),
        new("name of 201 characters", $$"""{ "name": "{{Name201}}", "quantity": 1 }""", "Name"),
        new("quantity 0", """{ "name": "Milk", "quantity": 0 }""", "Quantity"),
        new("negative quantity", """{ "name": "Milk", "quantity": -1 }""", "Quantity"),
        new("decimal quantity", """{ "name": "Milk", "quantity": 1.5 }""", "Quantity"),
        new("quantity larger than int", """{ "name": "Milk", "quantity": 99999999999 }""", "Quantity"),
        new("missing quantity", """{ "name": "Milk" }""", "Quantity"),
    ];

    // ---- Invalid input gives 400 -------------------------------------------

    [Test]
    public async Task Invalid_body_gives_400_naming_the_field(
        [Values("POST", "PUT")] string method,
        [ValueSource(nameof(InvalidBodies))] InvalidBody body)
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var existing = await CreateItemAsync(client);
        var url = method == "POST" ? "/items" : $"/items/{existing.Id}";

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url)
        {
            Content = new StringContent(body.Json, Encoding.UTF8, "application/json"),
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await ErrorKeysAsync(response), Has.Some.Contains(body.Field).IgnoreCase,
            "The validation errors should mention the invalid field.");

        if (method == "PUT")
        {
            Assert.That(await client.GetFromJsonAsync<ItemResponse>($"/items/{existing.Id}"), Is.EqualTo(existing),
                "A rejected update must not change the item.");
        }
    }

    // ---- Valid edge cases ---------------------------------------------------

    [Test]
    public async Task Name_of_exactly_200_characters_is_accepted()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var response = await client.PostAsJsonAsync("/items", new { name = Name200, quantity = 1 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((await response.Content.ReadFromJsonAsync<ItemResponse>())!.Name, Is.EqualTo(Name200));
    }

    [Test]
    public async Task Name_is_trimmed_on_create()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var response = await client.PostAsJsonAsync("/items", new { name = "  Milk  ", quantity = 1 });

        var item = (await response.Content.ReadFromJsonAsync<ItemResponse>())!;
        Assert.That(item.Name, Is.EqualTo("Milk"));
        Assert.That((await client.GetFromJsonAsync<ItemResponse>($"/items/{item.Id}"))!.Name, Is.EqualTo("Milk"));
    }

    [Test]
    public async Task Name_is_trimmed_on_update()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var item = await CreateItemAsync(client);

        var response = await client.PutAsJsonAsync($"/items/{item.Id}", new { name = "  Oat milk  ", quantity = 2 });

        Assert.That((await response.Content.ReadFromJsonAsync<ItemResponse>())!.Name, Is.EqualTo("Oat milk"));
    }

    [Test]
    public async Task Id_in_create_body_is_ignored()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var chosenId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync("/items", new { id = chosenId, name = "Milk", quantity = 1 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That((await response.Content.ReadFromJsonAsync<ItemResponse>())!.Id, Is.Not.EqualTo(chosenId));
        Assert.That((await client.GetAsync($"/items/{chosenId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Id_in_update_body_cannot_redirect_the_update_to_another_item()
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);
        var target = await CreateItemAsync(client);
        var other = await CreateItemAsync(client);

        var response = await client.PutAsJsonAsync($"/items/{target.Id}", new { id = other.Id, name = "Changed", quantity = 5 });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await client.GetFromJsonAsync<ItemResponse>($"/items/{target.Id}"),
            Is.EqualTo(target with { Name = "Changed", Quantity = 5 }));
        Assert.That(await client.GetFromJsonAsync<ItemResponse>($"/items/{other.Id}"), Is.EqualTo(other));
    }

    // ---- Unknown or malformed ids ------------------------------------------

    [TestCase("GET")]
    [TestCase("PUT")]
    [TestCase("DELETE")]
    public async Task Unknown_id_gives_404(string method)
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"/items/{Guid.NewGuid()}")
        {
            Content = method == "PUT" ? JsonContent.Create(new { name = "Milk", quantity = 1 }) : null,
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [TestCase("123")]
    [TestCase("not-a-guid")]
    [TestCase("1 OR 1=1")]
    public async Task Id_that_is_not_a_guid_gives_404(string id)
    {
        var client = await TestEnvironment.Api.CreateClientAsync(TestUsers.Admin);

        var response = await client.GetAsync($"/items/{Uri.EscapeDataString(id)}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // ---- Helpers -----------------------------------------------------------

    private static async Task<ItemResponse> CreateItemAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/items", new { name = $"Item {Guid.NewGuid()}", quantity = 1 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ItemResponse>())!;
    }

    /// <summary>The keys of the "errors" object in a validation problem response.</summary>
    private static async Task<List<string>> ErrorKeysAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.TryGetProperty("errors", out var errors)
            ? errors.EnumerateObject().Select(p => p.Name).ToList()
            : [];
    }
}
