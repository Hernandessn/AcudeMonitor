
using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class ReadEndpointsTests
{
    private readonly ApiFixture _fixture;
    private readonly AuthenticatedClientHelper _clients;

    public ReadEndpointsTests(ApiFixture fixture)
    {
        _fixture = fixture;
        _clients = new AuthenticatedClientHelper(fixture.Factory);
    }

    [Fact]
    public async Task GetReservoir_WithAdminToken_ReturnsReservoirDetails()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoir = await CreateReservoirWithDetailsAsync(client);

        using var response = await client.GetAsync($"/api/reservoirs/{reservoir.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var root = document.RootElement;

        Assert.Equal(reservoir.Id, root.GetProperty("id").GetGuid());
        Assert.Equal(reservoir.Name, root.GetProperty("name").GetString());
        Assert.Equal(reservoir.Notes, root.GetProperty("notes").GetString());

        var outline = root.GetProperty("outline");

        Assert.Equal(3, outline.GetArrayLength());

        Assert.Equal(-5.09, outline[0].GetProperty("latitude").GetDouble());
        Assert.Equal(-42.80, outline[0].GetProperty("longitude").GetDouble());

        Assert.Equal(-5.10, outline[1].GetProperty("latitude").GetDouble());
        Assert.Equal(-42.81, outline[1].GetProperty("longitude").GetDouble());

        Assert.Equal(-5.11, outline[2].GetProperty("latitude").GetDouble());
        Assert.Equal(-42.79, outline[2].GetProperty("longitude").GetDouble());
    }

    [Fact]
    public async Task GetReservoir_WithNonexistentId_ReturnsNotFound()
    {
        using var client = await _clients.CreateAdminClientAsync();

        using var response = await client.GetAsync(
            $"/api/reservoirs/{Guid.NewGuid()}");

        await AssertNotFoundAsync(response);
    }

    [Fact]
    public async Task GetSurvey_ReturnsCurrentAndCompletedState()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        var measurementIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var measuredAt = DateTimeOffset.Parse("2026-12-01T12:10:00Z");

        var payload = ApiScenarios.BuildMeasurementsJson(measurementIds, measuredAt);

        using var measurementResponse = await ApiScenarios.SendMeasurementsAsync(
            client, surveyId, payload);

        Assert.Equal(HttpStatusCode.OK, measurementResponse.StatusCode);

        using var response = await client.GetAsync($"/api/surveys/{surveyId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using (var document = await JsonDocument.ParseAsync(
                   await response.Content.ReadAsStreamAsync()))
        {
            var root = document.RootElement;

            Assert.Equal(surveyId, root.GetProperty("id").GetGuid());
            Assert.Equal(reservoirId, root.GetProperty("reservoirId").GetGuid());
            Assert.Equal("InProgress", root.GetProperty("status").GetString());
            Assert.Equal(2, root.GetProperty("measurementCount").GetInt32());
            Assert.True(root.GetProperty("completedAt").ValueKind == JsonValueKind.Null);

            Assert.Equal(
                DateTimeOffset.Parse("2026-12-01T12:00:00Z"),
                DateTimeOffset.Parse(root.GetProperty("startedAt").GetString()!));
        }

        using var completionResponse = await ApiScenarios.CompleteSurveyAsync(
            client, surveyId);

        Assert.Equal(HttpStatusCode.OK, completionResponse.StatusCode);

        using var completedResponse = await client.GetAsync(
            $"/api/surveys/{surveyId}");

        Assert.Equal(HttpStatusCode.OK, completedResponse.StatusCode);

        using var completedDocument = await JsonDocument.ParseAsync(
            await completedResponse.Content.ReadAsStreamAsync());

        var completedRoot = completedDocument.RootElement;

        Assert.Equal("Completed", completedRoot.GetProperty("status").GetString());

        Assert.Equal(
            DateTimeOffset.Parse("2026-12-01T13:00:00Z"),
            DateTimeOffset.Parse(
                completedRoot.GetProperty("completedAt").GetString()!));
    }

    [Fact]
    public async Task GetSurvey_WithNonexistentId_ReturnsNotFound()
    {
        using var client = await _clients.CreateAdminClientAsync();

        using var response = await client.GetAsync(
            $"/api/surveys/{Guid.NewGuid()}");

        await AssertNotFoundAsync(response);
    }

    [Fact]
    public async Task GetMeasurements_FollowsCursorWithoutOmissionsOrDuplicates()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        var baseTime = DateTimeOffset.Parse("2026-12-01T12:00:00Z");

        var measurements = Enumerable.Range(1, 5)
            .Select(i => (
                Id: Guid.Parse($"00000000-0000-0000-0000-{6 - i:000000000000}"),
                MeasuredAt: baseTime.AddMinutes(i)))
            .ToArray();

        await SendMeasurementsAsync(client, surveyId, measurements);

        var actualIds = await ReadAllMeasurementPagesAsync(
            client, surveyId, pageSize: 2);

        var expectedIds = measurements
            .OrderBy(x => x.MeasuredAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
        Assert.Equal(actualIds.Length, actualIds.Distinct().Count());
    }

    [Fact]
    public async Task GetMeasurements_UsesIdToBreakTiesAcrossPages()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        var measuredAt = DateTimeOffset.Parse("2026-12-01T12:00:00Z");

        var measurements = new[]
        {
            (
                Id: Guid.Parse("50000000-0000-0000-0000-000000000005"),
                MeasuredAt: measuredAt
            ),
            (
                Id: Guid.Parse("20000000-0000-0000-0000-000000000002"),
                MeasuredAt: measuredAt
            ),
            (
                Id: Guid.Parse("40000000-0000-0000-0000-000000000004"),
                MeasuredAt: measuredAt
            ),
            (
                Id: Guid.Parse("10000000-0000-0000-0000-000000000001"),
                MeasuredAt: measuredAt
            ),
            (
                Id: Guid.Parse("30000000-0000-0000-0000-000000000003"),
                MeasuredAt: measuredAt
            )
        };

        await SendMeasurementsAsync(client, surveyId, measurements);

        var actualIds = await ReadAllMeasurementPagesAsync(
            client, surveyId, pageSize: 2);

        var expectedIds = measurements
            .OrderBy(x => x.MeasuredAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
        Assert.Equal(actualIds.Length, actualIds.Distinct().Count());
    }

    [Fact]
    public async Task GetMeasurements_WithoutPageSize_UsesDefaultAndReturnsAllMeasurements()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        var ids = Enumerable.Range(1, 5)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var payload = ApiScenarios.BuildMeasurementsJson(
            ids, DateTimeOffset.Parse("2026-12-01T12:00:00Z"));

        using var sendResponse = await ApiScenarios.SendMeasurementsAsync(
            client, surveyId, payload);

        Assert.Equal(HttpStatusCode.OK, sendResponse.StatusCode);

        using var response = await client.GetAsync(
            $"/api/surveys/{surveyId}/measurements");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var root = document.RootElement;
        var items = root.GetProperty("items");

        Assert.Equal(ids.Length, items.GetArrayLength());
        Assert.True(items.GetArrayLength() <= 100);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1001")]
    [InlineData("abc")]
    public async Task GetMeasurements_WithInvalidPageSize_ReturnsBadRequest(
        string pageSize)
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        using var response = await client.GetAsync(
            $"/api/surveys/{surveyId}/measurements?pageSize={pageSize}");

        await AssertValidationErrorAsync(response, "pageSize");
    }

    [Fact]
    public async Task GetMeasurements_WithInvalidCursor_ReturnsBadRequest()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        var surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        var invalidCursor = Uri.EscapeDataString("!!!");

        using var response = await client.GetAsync(
            $"/api/surveys/{surveyId}/measurements?pageSize=2&cursor={invalidCursor}");

        await AssertValidationErrorAsync(response, "cursor");
    }

    [Fact]
    public async Task GetMeasurements_WithNonexistentSurvey_ReturnsNotFound()
    {
        using var client = await _clients.CreateAdminClientAsync();

        using var response = await client.GetAsync(
            $"/api/surveys/{Guid.NewGuid()}/measurements");

        await AssertNotFoundAsync(response);
    }

    [Theory]
    [InlineData("reservoir", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("reservoir", "device", HttpStatusCode.Forbidden)]
    [InlineData("reservoir", "admin", HttpStatusCode.OK)]
    [InlineData("survey", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("survey", "device", HttpStatusCode.Forbidden)]
    [InlineData("survey", "admin", HttpStatusCode.OK)]
    [InlineData("measurements", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("measurements", "device", HttpStatusCode.Forbidden)]
    [InlineData("measurements", "admin", HttpStatusCode.OK)]
    public async Task ReadEndpoints_EnforceAuthorization(
        string endpoint,
        string role,
        HttpStatusCode expectedStatus)
    {
        using var admin = await _clients.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(admin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(admin, reservoirId);

        var path = endpoint switch
        {
            "reservoir" => $"/api/reservoirs/{reservoirId}",
            "survey" => $"/api/surveys/{surveyId}",
            "measurements" => $"/api/surveys/{surveyId}/measurements",
            _ => throw new ArgumentOutOfRangeException(nameof(endpoint))
        };

        using var client = role switch
        {
            "anonymous" => _fixture.Factory.CreateClient(),
            "device" => await _clients.CreateDeviceClientAsync(),
            "admin" => await _clients.CreateAdminClientAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        using var response = await client.GetAsync(path);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task CreatedResources_LocationCanBeUsedToRetrieveResource()
    {
        using var client = await _clients.CreateAdminClientAsync();

        var reservoirPayload = """
        {
          "name": "Reservatório Location Test",
          "outline": [
            { "latitude": -5.09, "longitude": -42.80 },
            { "latitude": -5.10, "longitude": -42.81 },
            { "latitude": -5.11, "longitude": -42.79 }
          ],
          "notes": "Teste de acesso pelo Location"
        }
        """;

        using var reservoirResponse = await client.PostAsync(
            "/api/reservoirs",
            new StringContent(reservoirPayload, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, reservoirResponse.StatusCode);
        Assert.NotNull(reservoirResponse.Headers.Location);

        using var reservoirDocument = await JsonDocument.ParseAsync(
            await reservoirResponse.Content.ReadAsStreamAsync());

        var reservoirId = reservoirDocument.RootElement
            .GetProperty("id")
            .GetGuid();

        using var reservoirGetResponse = await client.GetAsync(
            reservoirResponse.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, reservoirGetResponse.StatusCode);

        using var reservoirGetDocument = await JsonDocument.ParseAsync(
            await reservoirGetResponse.Content.ReadAsStreamAsync());

        Assert.Equal(
            reservoirId,
            reservoirGetDocument.RootElement.GetProperty("id").GetGuid());

        var surveyPayload = $$"""
        {
          "reservoirId": "{{reservoirId}}",
          "startedAt": "2026-12-01T12:00:00Z",
          "equipment": "Equipamento Location",
          "observations": "Teste de acesso pelo Location"
        }
        """;

        using var surveyResponse = await client.PostAsync(
            "/api/surveys",
            new StringContent(surveyPayload, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, surveyResponse.StatusCode);
        Assert.NotNull(surveyResponse.Headers.Location);

        using var surveyDocument = await JsonDocument.ParseAsync(
            await surveyResponse.Content.ReadAsStreamAsync());

        var surveyId = surveyDocument.RootElement
            .GetProperty("id")
            .GetGuid();

        using var surveyGetResponse = await client.GetAsync(
            surveyResponse.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, surveyGetResponse.StatusCode);

        using var surveyGetDocument = await JsonDocument.ParseAsync(
            await surveyGetResponse.Content.ReadAsStreamAsync());

        Assert.Equal(
            surveyId,
            surveyGetDocument.RootElement.GetProperty("id").GetGuid());
    }

    private async Task<(Guid Id, string Name, string Notes)>
        CreateReservoirWithDetailsAsync(HttpClient client)
    {
        var name = $"Reservatório de leitura {Guid.NewGuid():N}";
        const string notes = "Notas para validar o endpoint de leitura.";

        var payload = $$"""
        {
          "name": "{{name}}",
          "outline": [
            { "latitude": -5.09, "longitude": -42.80 },
            { "latitude": -5.10, "longitude": -42.81 },
            { "latitude": -5.11, "longitude": -42.79 }
          ],
          "notes": "{{notes}}"
        }
        """;

        using var response = await client.PostAsync(
            "/api/reservoirs",
            new StringContent(payload, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        return (
            document.RootElement.GetProperty("id").GetGuid(),
            name,
            notes);
    }

    private static async Task SendMeasurementsAsync(
        HttpClient client,
        Guid surveyId,
        (Guid Id, DateTimeOffset MeasuredAt)[] measurements)
    {
        var payload = JsonSerializer.Serialize(
            new
            {
                measurements = measurements.Select(item => new
                {
                    id = item.Id,
                    latitude = -5.09,
                    longitude = -42.80,
                    depthMeters = 5,
                    temperatureC = 28,
                    turbidityNtu = 12,
                    measuredAt = item.MeasuredAt
                })
            },
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        using var response = await ApiScenarios.SendMeasurementsAsync(
            client, surveyId, payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<Guid[]> ReadAllMeasurementPagesAsync(
        HttpClient client,
        Guid surveyId,
        int pageSize)
    {
        var ids = new List<Guid>();
        string? cursor = null;
        var finished = false;

        for (var page = 0; page < 20; page++)
        {
            var url = $"/api/surveys/{surveyId}/measurements?pageSize={pageSize}";

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                url += $"&cursor={Uri.EscapeDataString(cursor)}";
            }

            using var response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync());

            var root = document.RootElement;

            foreach (var item in root.GetProperty("items").EnumerateArray())
            {
                ids.Add(item.GetProperty("id").GetGuid());
            }

            Assert.True(
                root.TryGetProperty("nextCursor", out var nextCursor),
                "The response must contain the nextCursor property.");

            if (nextCursor.ValueKind == JsonValueKind.Null)
            {
                finished = true;
                break;
            }

            cursor = nextCursor.GetString();

            Assert.False(
                string.IsNullOrWhiteSpace(cursor),
                "The API returned an empty nextCursor.");
        }

        Assert.True(
            finished,
            "Pagination did not finish after 20 pages. Verify that the cursor is being applied.");

        return ids.ToArray();
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        Assert.Equal(
            "O recurso solicitado não foi encontrado.",
            document.RootElement.GetProperty("detail").GetString());
    }

    private static async Task AssertValidationErrorAsync(
        HttpResponseMessage response,
        string expectedKey)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(
            errors.TryGetProperty(expectedKey, out var messages),
            $"The response does not contain the validation key '{expectedKey}'.");

        Assert.True(messages.GetArrayLength() > 0);
    }
}
