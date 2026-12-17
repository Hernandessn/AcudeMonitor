using AcudeMonitor.Api.Contracts.Reservoirs;
using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class ReservoirsControllerTests
{
    private readonly ApiFixture _fixture;

    public ReservoirsControllerTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Create_WithAdminToken_ShouldPersistReservoir()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();
        var outline = new List<CoordinateRequest>
        {
            new CoordinateRequest{
                Latitude = 10,
                Longitude = 20
            },
            new CoordinateRequest{
                Latitude = 11,
                Longitude = 21
            },
            new CoordinateRequest{
                Latitude = 12,
                Longitude = 20
            }
        };
        var request = new CreateReservoirRequest
        {
            Name = "Reservatório de Integração",
            Outline = outline,
            Notes = "Reservatório criado pelo teste de integração."
        };

        using var response = await client.PostAsJsonAsync("/api/reservoirs", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdReservoir = await response.Content
            .ReadFromJsonAsync<CreateReservoirResponse>();

        Assert.NotNull(createdReservoir);

        Guid reservoirId = createdReservoir!.Id;

        await using var context = _fixture.CreateContext();

        var reservoir = await context.Reservoirs.FirstOrDefaultAsync(r => r.Id == reservoirId);

        Assert.NotNull(reservoir);

        Assert.Equal(request.Name, reservoir.Name);
        Assert.Equal(request.Notes, reservoir.Notes);

        Assert.Equal(3, reservoir.Outline.Count);

        Assert.Equal(10, reservoir.Outline[0].Latitude);
        Assert.Equal(20, reservoir.Outline[0].Longitude);

        Assert.Equal(11, reservoir.Outline[1].Latitude);
        Assert.Equal(21, reservoir.Outline[1].Longitude);

        Assert.Equal(12, reservoir.Outline[2].Latitude);
        Assert.Equal(20, reservoir.Outline[2].Longitude);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreatedWithCorrectLocation()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();
        string jsonPayload = """
        {
            "name": "Reservatório de Integração",
            "outline": [
                { "latitude": 10, "longitude": 20 },
                { "latitude": 11, "longitude": 21 },
                { "latitude": 12, "longitude": 20 }
            ],
            "notes": "Reservatório criado pelo teste de integração."
        }
        """;

        using var content = new StringContent(
            jsonPayload,
            Encoding.UTF8,
            "application/json"
        );

        using var response = await client.PostAsync("/api/reservoirs", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        var location = response.Headers.Location;

        Assert.NotNull(location);
        Assert.StartsWith("/api/reservoirs/", location.AbsolutePath);

        using var document = JsonDocument.Parse(
           await response.Content.ReadAsStringAsync()
       );

        Guid responseId = document.RootElement
            .GetProperty("id")
            .GetGuid();

        string locationId = location.AbsolutePath.Split('/').Last();
        Guid locationGuid = Guid.Parse(locationId);

        Assert.Equal(responseId, locationGuid);
    }

    [Fact]
    public async Task Create_WithEmptyName_ReturnsBadRequestWithExpectedValidationError()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();
        var jsonPayload = """
        {
            "name": "",
            "outline": [
                { "latitude": 10, "longitude": 20 },
                { "latitude": 11, "longitude": 21 },
                { "latitude": 12, "longitude": 20 }
            ],
            "notes": "Reservatório criado pelo teste de integração."
        }
        """;
        using var content = new StringContent(
            jsonPayload,
            Encoding.UTF8,
            "application/json"
        );

        using var response = await client.PostAsync("/api/reservoirs", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        var errors = document.RootElement.GetProperty("errors");

        Assert.Single(errors.EnumerateObject());

        var nameErrors = errors.GetProperty("name");

        Assert.Single(nameErrors.EnumerateArray());

        Assert.Equal(
            "'Name' deve ser informado.",
            nameErrors[0].GetString()
        );
    }
}
