using AcudeMonitor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MySql;

namespace AcudeMonitor.Infrastructure.Tests.Fixtures;

public class MySqlFixture : IAsyncLifetime
{
    private readonly MySqlContainer _mySqlContainer;
    private string? _connectionString;
    public MySqlFixture()
    {
        // Keep this version in sync with the image defined in docker-compose.yml.
        _mySqlContainer = new MySqlBuilder("mysql:8.4.13")
            .WithDatabase("acudemonitor_test")
            .WithUsername("testuser")
            .WithPassword("testpassword")
            .Build();
    }
    public async Task InitializeAsync()
    {
        await _mySqlContainer.StartAsync();

        _connectionString = _mySqlContainer.GetConnectionString();

        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }
    public AppDbContext CreateContext()
    {
        if(string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException("Connection string is not initialized.");
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(_connectionString)
            .Options;

        return new AppDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _mySqlContainer.DisposeAsync();
    }
}
