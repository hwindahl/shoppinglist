namespace ShoppingList.Api.Tests;

public record TestUser(string Email, string Password);

/// <summary>
/// The users the API seeds on startup. The passwords are passed to the API through
/// configuration by <see cref="ShoppingListApiFactory"/>, so they only exist in the
/// throwaway test database.
/// </summary>
public static class TestUsers
{
    public static readonly TestUser Admin = new("admin@example.com", "Admin_Test_Passw0rd!");
    public static readonly TestUser User = new("user@example.com", "User_Test_Passw0rd!");
}
