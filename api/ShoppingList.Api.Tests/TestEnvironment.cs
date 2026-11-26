using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace ShoppingList.Api.Tests;

/// <summary>
/// Runs once for all tests in this assembly: starts a fresh SQL Server container
/// and the API on top of it, and removes both when the test run is finished.
/// Requires Docker to be running.
/// </summary>
[SetUpFixture]
public class TestEnvironment
{
    private static MsSqlContainer? _database;
    private static ShoppingListApiFactory? _api;

    public static ShoppingListApiFactory Api =>
        _api ?? throw new InvalidOperationException("The test environment has not been started.");

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        // Same image as docker-compose.yml (amd64 only; runs under Rosetta on Apple Silicon).
        _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await _database.StartAsync();

        var connectionString = new SqlConnectionStringBuilder(_database.GetConnectionString())
        {
            InitialCatalog = "ShoppingListTests",
        }.ConnectionString;

        _api = new ShoppingListApiFactory(connectionString);
        _ = _api.Server; // Starts the API now: migrates the database and seeds the users.
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
