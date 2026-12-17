using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class SurveysControllerTests
{
    private readonly ApiFixture _fixture;
    public SurveysControllerTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task StartSurvey_WithValidRequest_ReturnsCreatedWithCorrectLocationAndStatus()
    {
        var clientHelper = new AuthenticatedClientHelper(_fixture.Factory);

        using var client = await clientHelper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        
        string jsonPayload = $$"""
        {
            "reservoirId": "{{reservoirId:D}}",
            "startedAt": "2026-12-01T12:00:00Z",
            "equipment": "Equipamento de integração",
            "observations": "Levantamento criado pelo teste de integração"
        }
        """;

        using var content = new StringContent(
            jsonPayload,
            Encoding.UTF8,
            "application/json"
        );

        using var response = await client.PostAsync("/api/surveys", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        var location = response.Headers.Location;

        Assert.NotNull(location);
        Assert.StartsWith("/api/surveys/", location.AbsolutePath);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        Guid responseId = document.RootElement
            .GetProperty("id")
            .GetGuid();

        string locationId = location.AbsolutePath.Split('/').Last();
        Guid locationGuid = Guid.Parse(locationId);

        Assert.Equal(responseId, locationGuid);

        var statusElement = document.RootElement.GetProperty("status");

        Assert.Equal(JsonValueKind.String, statusElement.ValueKind);
        Assert.Equal("InProgress", statusElement.GetString());
    }
    [Fact]
    public async Task StartSurvey_WithNonexistentReservoir_ReturnsNotFound()
    {
        var clientHelper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await clientHelper.CreateAdminClientAsync();
        Guid nonexistentReservoirId = Guid.NewGuid();
        string jsonPayload = $$"""
        {
            "reservoirId": "{{nonexistentReservoirId:D}}",
            "startedAt": "2026-12-01T12:00:00Z",
            "equipment": "Equipamento de integração",
            "observations": "Levantamento criado pelo teste de integração"
        }
        """;
        using var content = new StringContent(
            jsonPayload,
            Encoding.UTF8,
            "application/json"
        );
        using var response = await client.PostAsync("/api/surveys", content);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        string? detail = document.RootElement
            .GetProperty("detail")
            .GetString();

        Assert.Equal(
            "O recurso solicitado não foi encontrado.",
            detail
        );
    }


    [Fact]
    public async Task ReceiveMeasurements_WithNonexistentSurvey_ReturnsNotFound()
    {
        var clientHelper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await clientHelper.CreateDeviceClientAsync();

        Guid nonexistentSurveyId = Guid.NewGuid();

        string jsonPayload = ApiScenarios.BuildMeasurementsJson(
            [Guid.NewGuid()],
            DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        using var response = await ApiScenarios.SendMeasurementsAsync(
            client,
            nonexistentSurveyId,
            jsonPayload);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        string? detail = document.RootElement
            .GetProperty("detail")
            .GetString();

        Assert.Equal(
            "O recurso solicitado não foi encontrado.",
            detail);
    }

    [Fact]
    public async Task CompleteSurvey_WithNonexistentSurvey_ReturnsNotFound()
    {
        var clientHelper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await clientHelper.CreateAdminClientAsync();

        Guid nonexistentSurveyId = Guid.NewGuid();

        using var response = await ApiScenarios.CompleteSurveyAsync(
            client,
            nonexistentSurveyId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        string? detail = document.RootElement
            .GetProperty("detail")
            .GetString();

        Assert.Equal(
            "O recurso solicitado não foi encontrado.",
            detail);
    }
    [Fact]
    public async Task ReceiveMeasurements_WithAdminToken_ReturnsOkAndPersistsMeasurements()
    {
        var clientHelper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await clientHelper.CreateAdminClientAsync();

        Guid reservoirId = await ApiScenarios.CreateReservoirAsync(client);
        Guid surveyId = await ApiScenarios.CreateSurveyAsync(client, reservoirId);

        Guid[] measurementIds =
        [
            Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid()
        ];

        string jsonPayload = ApiScenarios.BuildMeasurementsJson(
            measurementIds,
            DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        using var response = await ApiScenarios.SendMeasurementsAsync(
            client,
            surveyId,
            jsonPayload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        int persistedMeasurements = await ApiScenarios.CountMeasurementsAsync(
            _fixture,
            surveyId);

        Assert.Equal(measurementIds.Length, persistedMeasurements);
    }
}
