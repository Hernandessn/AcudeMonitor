using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Security.Cryptography;

namespace AcudeMonitor.Api.Tests.Factories;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string AdminUsername = "admin.integration";
    public const string AdminSecret = "Admin-Integration-Secret-2026-Only";
    public const string DeviceUsername = "device.integration";
    public const string DeviceSecret = "Device-Integration-Secret-2026-Only";
    public string JwtIssuer => _settings["Jwt:Issuer"];

    public string JwtAudience => _settings["Jwt:Audience"];

    public string JwtKey => _settings["Jwt:Key"];

    private readonly Dictionary<string, string> _settings;

    public CustomWebApplicationFactory(string connectionString)
    {
        _settings = new()
        {
            ["ConnectionStrings:DefaultConnection"] = connectionString,
            ["Jwt:Issuer"] = "AcudeMonitor.IntegrationTests",
            ["Jwt:Audience"] = "AcudeMonitor.IntegrationTests",
            ["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["Jwt:ExpirationInMinutes"] = "60",
            ["Authentication:Admin:Username"] = AdminUsername,
            ["Authentication:Admin:Secret"] = AdminSecret,
            ["Authentication:Device:Username"] = DeviceUsername,
            ["Authentication:Device:Secret"] = DeviceSecret
        };
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        foreach (var (key, value) in _settings)
            builder.UseSetting(key, value);
    }
}