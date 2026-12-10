using AcudeMonitor.Api.Authentication;
using AcudeMonitor.Api.Contracts.Authentication;
using AcudeMonitor.Api.Tests.Factories;
using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class AuthenticationTests
{
    private readonly ApiFixture _fixture;
    private readonly AuthenticatedClientHelper _helper;
    public AuthenticationTests(ApiFixture fixture)
    {
        _fixture = fixture;
        _helper = new AuthenticatedClientHelper(fixture.Factory);
    }
    private string CreateToken(
    byte[] keyBytes,
    string? audience = null,
    DateTime? expires = null)
    {
        var claims = new[]
        {
        new Claim("sub", CustomWebApplicationFactory.AdminUsername),
        new Claim("role", UserRoles.Admin),
        new Claim("jti", Guid.NewGuid().ToString())
    };

        var token = new JwtSecurityToken(
            issuer: _fixture.Factory.JwtIssuer,
            audience: audience ?? _fixture.Factory.JwtAudience,
            claims: claims,
            expires: expires ?? DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(keyBytes),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<HttpStatusCode> PostReservoirAsync(string token)
    {
        using var client = _fixture.Factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/reservoirs")
        {
            Content = JsonContent.Create(new { })
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    private static JsonNode RemoveTraceId(string json)
    {
        var node = JsonNode.Parse(json)
            ?? throw new InvalidOperationException("Invalid JSON response.");

        node.AsObject().Remove("traceId");

        return node;
    }

    [Fact]
    public async Task PostReservoir_WithCorrectlySignedToken_PassesAuthentication()
    {
        var keyBytes = Convert.FromBase64String(_fixture.Factory.JwtKey);

        var token = CreateToken(keyBytes);

        var statusCode = await PostReservoirAsync(token);

        Assert.Equal(HttpStatusCode.BadRequest, statusCode);
    }

    [Fact]
    public async Task PostReservoir_WithoutToken_ReturnsUnauthorized()
    {
        // Arrange
        var client = _fixture.Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/reservoirs", new { });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        Assert.Contains(
            "Bearer",
            response.Headers.WwwAuthenticate.ToString()
        );
    }
    [Fact]
    public async Task PostReservoir_WithInvalidSignature_ReturnsUnauthorized()
    {
        var alternativeKey = RandomNumberGenerator.GetBytes(32);

        var token = CreateToken(alternativeKey);

        var statusCode = await PostReservoirAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, statusCode);
    }
    [Theory]
    [InlineData("/api/reservoirs")]
    [InlineData("/api/surveys")]
    [InlineData("/api/surveys/3fa85f64-5717-4562-b3fc-2c963f66afa6/complete")]
    public async Task AdminEndpoints_WithDeviceToken_ReturnsForbidden(string http)
    {
        var clientDevice = await _helper.CreateDeviceClientAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, http);
        request.Content = JsonContent.Create(new { });

        using HttpResponseMessage response = await clientDevice.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Fact]
    public async Task Login_WithInvalidAdminSecret_ReturnsUnauthorized()
    {
        using var client = _fixture.Factory.CreateClient();
        var tokenRequest = new TokenRequest
        {
            Username = CustomWebApplicationFactory.AdminUsername,
            Secret = "secret"
        };
        var response = await client.PostAsJsonAsync("/api/auth/token", tokenRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact]
    public async Task Login_WithUnknownUsername_ReturnsUnauthorized()
    {
        using var client = _fixture.Factory.CreateClient();

        // Usuário inexistente
        var tokenRequest = new TokenRequest
        {
            Username = "user",
            Secret = CustomWebApplicationFactory.AdminSecret
        };

        // Administrador existente com segredo incorreto
        var invalidAdminRequest = new TokenRequest
        {
            Username = CustomWebApplicationFactory.AdminUsername,
            Secret = "secret"
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/auth/token", tokenRequest);

        using var responseUnknown = await client.PostAsJsonAsync(
            "/api/auth/token", invalidAdminRequest);

        var unknownUserBody = await response.Content.ReadAsStringAsync();
        var invalidAdminBody = await responseUnknown.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, responseUnknown.StatusCode);

        var unknownUserJson = RemoveTraceId(unknownUserBody);
        var invalidAdminJson = RemoveTraceId(invalidAdminBody);

        Assert.True(JsonNode.DeepEquals(unknownUserJson, invalidAdminJson));

        Assert.DoesNotContain("user", unknownUserBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            CustomWebApplicationFactory.AdminUsername,
            unknownUserBody,
            StringComparison.OrdinalIgnoreCase
        );
    }
    [Fact]
    public async Task GetHealth_WithoutToken_ReturnsOk()
    {
        using var client = _fixture.Factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task PostReservoir_WithExpiredToken_ReturnsUnauthorized()
    {
        var keyBytes = Convert.FromBase64String(_fixture.Factory.JwtKey);

        var token = CreateToken(
            keyBytes,
            expires: DateTime.UtcNow.AddMinutes(-5));

        var statusCode = await PostReservoirAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, statusCode);
    }

    [Fact]
    public async Task PostReservoir_WithIncorrectAudience_ReturnsUnauthorized()
    {
        var keyBytes = Convert.FromBase64String(_fixture.Factory.JwtKey);

        var token = CreateToken(
            keyBytes,
            audience: "outra-api");

        var statusCode = await PostReservoirAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, statusCode);
    }

}
