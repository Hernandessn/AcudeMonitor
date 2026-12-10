
using AcudeMonitor.Api.Tests.Fixtures;
using System.Net;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class OpenApiAvailabilityTests
{
    private readonly ApiFixture _fixture;

    public OpenApiAvailabilityTests(ApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar")]
    [InlineData("/scalar/v1")]
    public async Task DocumentationEndpoints_InTestingEnvironment_ReturnUnauthorized(
        string endpoint)
    {
        using var client = _fixture.Factory.CreateClient();

        using var response = await client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
