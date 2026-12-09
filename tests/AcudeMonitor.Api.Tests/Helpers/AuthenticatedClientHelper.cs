using AcudeMonitor.Api.Contracts.Authentication;
using AcudeMonitor.Api.Tests.Factories;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net.Http.Headers;

namespace AcudeMonitor.Api.Tests.Helpers;

public class AuthenticatedClientHelper
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthenticatedClientHelper(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }
    private async Task<HttpClient> CreateAuthenticatedClientAsync(string username, string secret)
    {
        var client = _factory.CreateClient();
        var tokenRequest = new TokenRequest
        {
            Username = username,
            Secret = secret,
        };

        var response = await client.PostAsJsonAsync("/api/auth/token", tokenRequest);

        response.EnsureSuccessStatusCode();

        var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();

        if (tokenResponse is null || string.IsNullOrWhiteSpace(tokenResponse.Token))
            throw new InvalidOperationException("Não foi possível obter o token JWT.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenResponse.Token);

        return client;

    }
    public Task<HttpClient> CreateAdminClientAsync() =>
        CreateAuthenticatedClientAsync(
            CustomWebApplicationFactory.AdminUsername,
            CustomWebApplicationFactory.AdminSecret);

    public Task<HttpClient> CreateDeviceClientAsync() =>
        CreateAuthenticatedClientAsync(
            CustomWebApplicationFactory.DeviceUsername,
            CustomWebApplicationFactory.DeviceSecret);
}
