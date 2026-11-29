using AcudeMonitor.Api.Tests.Factories;
using AcudeMonitor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MySql;

namespace AcudeMonitor.Api.Tests.Fixtures;

public class ApiFixture : IAsyncLifetime
{
    private readonly MySqlContainer _mySqlContainer;
    private string? _connectionString;
    private CustomWebApplicationFactory? _factory;

    public CustomWebApplicationFactory Factory =>
        _factory ?? throw new InvalidOperationException("Fixture not initialized.");

    public ApiFixture()
    {
        // Keep this version in sync with docker-compose.yml.
        _mySqlContainer = new MySqlBuilder("mysql:8.4.13")
            .WithDatabase("acudemonitor_api_test")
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

        _factory = new CustomWebApplicationFactory(_connectionString);
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(_connectionString
                ?? throw new InvalidOperationException("Fixture not initialized."))
            .Options;

        return new AppDbContext(options);
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();

        await _mySqlContainer.DisposeAsync();
    }
}