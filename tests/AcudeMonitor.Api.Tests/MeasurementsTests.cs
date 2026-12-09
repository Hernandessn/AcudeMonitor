using AcudeMonitor.Api.Contracts.Surveys;
using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using System.Net;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class MeasurementsTests
{
    private readonly ApiFixture _fixture;
    public MeasurementsTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ReceiveMeasurements_WithValidBatch_ReturnsAcceptedMeasurements()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var ids = Enumerable.Range(0, 3)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var measuredAt = new DateTimeOffset(
            2026, 12, 1, 12, 10, 0, TimeSpan.Zero);

        var jsonPayload = ApiScenarios.BuildMeasurementsJson(ids, measuredAt);

        using var response = await ApiScenarios.SendMeasurementsAsync(deviceClient, surveyId, jsonPayload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var root = document.RootElement;

        var accepted = root.GetProperty("accepted");
        var acceptedIds = accepted
            .EnumerateArray()
            .Select(item => item.GetGuid())
            .ToHashSet();

        Assert.Equal(ids.ToHashSet(), acceptedIds);

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(_fixture, surveyId);

        Assert.Equal(3, measurementCount);

        var alreadyExisted = root.GetProperty("alreadyExisted");

        Assert.Equal(ids.Length, accepted.GetArrayLength());
        Assert.Equal(0, alreadyExisted.GetArrayLength());
    }

    [Fact]
    public async Task ReceiveMeasurements_WithSameBatchAgain_ReturnsAlreadyExistedWithoutDuplicates()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var ids = Enumerable.Range(0, 3)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var jsonPayload = ApiScenarios.BuildMeasurementsJson(ids, DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        using var response1 = await ApiScenarios.SendMeasurementsAsync(deviceClient, surveyId, jsonPayload);
        using var response2 = await ApiScenarios.SendMeasurementsAsync(deviceClient, surveyId, jsonPayload);

        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response2.Content.ReadAsStreamAsync());

        var root = document.RootElement;

        var accepted = root.GetProperty("accepted");
        var acceptedIds = accepted
            .EnumerateArray()
            .Select(item => item.GetGuid())
            .ToHashSet();

        Assert.Empty(acceptedIds);

        var alreadyExisted = root.GetProperty("alreadyExisted");
        var alreadyExistedIds = alreadyExisted
            .EnumerateArray()
            .Select(item => item.GetGuid())
            .ToHashSet();

        Assert.Equal(ids.ToHashSet(), alreadyExistedIds);

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(_fixture, surveyId);

        Assert.Equal(3, measurementCount);
        Assert.Equal(3, alreadyExisted.GetArrayLength());
    }

    [Fact]
    public async Task ReceiveMeasurements_WithInvalidLatitude_ReturnsBadRequestWithExpectedValidationError()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var measurementId = Guid.NewGuid();

        var jsonPayload = $$"""
        {
          "measurements": [
            {
              "id": "{{measurementId}}",
              "latitude": 91,
              "longitude": -42.80,
              "depthMeters": 5,
              "temperatureC": 28,
              "turbidityNtu": 12,
              "measuredAt": "2026-12-01T12:10:00Z"
            }
          ]
        }
        """;

        using var response = await ApiScenarios.SendMeasurementsAsync(
            deviceClient,
            surveyId,
            jsonPayload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var errors = document.RootElement.GetProperty("errors");

        Assert.Single(errors.EnumerateObject());

        Assert.True(
            errors.TryGetProperty("measurements[0].latitude", out var latitudeErrors));

        Assert.True(latitudeErrors.GetArrayLength() > 0);

        Assert.Equal(
            "A latitude deve estar entre -90 e 90.",
            latitudeErrors[0].GetString());

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(_fixture, surveyId);
        Assert.Equal(0, measurementCount);
    }

    [Fact]
    public async Task ReceiveMeasurements_WithMissingLatitude_ReturnsBadRequestWithExpectedValidationError()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var measurementId = Guid.NewGuid();
        var jsonPayload = $$"""
        {
          "measurements": [
            {
              "id": "{{measurementId}}",
              "longitude": -42.80,
              "depthMeters": 5,
              "temperatureC": 28,
              "turbidityNtu": 12,
              "measuredAt": "2026-12-01T12:10:00Z"
            }
          ]
        }
        """;
        using var response = await ApiScenarios.SendMeasurementsAsync(
            deviceClient,
            surveyId,
            jsonPayload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var errors = document.RootElement.GetProperty("errors");

        Assert.Single(errors.EnumerateObject());
        Assert.True(
            errors.TryGetProperty("measurements[0].latitude", out var latitudeErrors));

        Assert.True(latitudeErrors.GetArrayLength() > 0);

        Assert.Equal(
            "O campo 'latitude' é obrigatório.",
            latitudeErrors[0].GetString());

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(_fixture, surveyId);
        Assert.Equal(0, measurementCount);
    }
    [Fact]
    public async Task ReceiveMeasurements_WithInvalidLatitudeType_ReturnsBadRequestWithoutExposingTechnicalDetails()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var measurementId = Guid.NewGuid();

        var jsonPayload = $$"""
    {
      "measurements": [
        {
          "id": "{{measurementId}}",
          "latitude": "texto-invalido",
          "longitude": -42.80,
          "depthMeters": 5,
          "temperatureC": 28,
          "turbidityNtu": 12,
          "measuredAt": "2026-12-01T12:10:00Z"
        }
      ]
    }
    """;

        using var response = await ApiScenarios.SendMeasurementsAsync(
            deviceClient,
            surveyId,
            jsonPayload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var responseBody = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");

        Assert.Single(errors.EnumerateObject());

        Assert.True(
            errors.TryGetProperty("measurements[0].latitude", out var latitudeErrors));

        Assert.Equal(
            "O valor informado possui um formato ou tipo inválido.",
            latitudeErrors[0].GetString());

        Assert.DoesNotContain("System.Text.Json", responseBody);
        Assert.DoesNotContain("JsonException", responseBody);
        Assert.DoesNotContain("BytePositionInLine", responseBody);
        Assert.DoesNotContain("LineNumber", responseBody);

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(
            _fixture,
            surveyId);

        Assert.Equal(0, measurementCount);
    }
    [Fact]
    public async Task ReceiveMeasurements_AfterSurveyCompletion_ReturnsBadRequestWithoutAddingMeasurements()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        var firstMeasurementId = Guid.NewGuid();
        var firstJsonPayload = ApiScenarios.BuildMeasurementsJson(
            new[] { firstMeasurementId },
            DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        using var response = await ApiScenarios.SendMeasurementsAsync(
            deviceClient,
            surveyId,
            firstJsonPayload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var completionResponse = await ApiScenarios.CompleteSurveyAsync(
            clientAdmin,
            surveyId);

        Assert.Equal(HttpStatusCode.OK, completionResponse.StatusCode);

        var completeContent = await completionResponse.Content.ReadAsStringAsync();
        using var completeDocument = JsonDocument.Parse(completeContent);

        Assert.Equal(
            "Completed",
            completeDocument.RootElement.GetProperty("status").GetString());

        var secondMeasurementId = Guid.NewGuid();
        var secondJsonPayload = ApiScenarios.BuildMeasurementsJson(
            new[] { secondMeasurementId },
            DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        using var secondResponse = await ApiScenarios.SendMeasurementsAsync(
            deviceClient,
            surveyId,
            secondJsonPayload);

        Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);

        using var document = await JsonDocument.ParseAsync(
         await secondResponse.Content.ReadAsStreamAsync());

        var detail = document.RootElement.GetProperty("detail").GetString();

        Assert.Equal(
            "Só é possível adicionar medições a um levantamento em andamento.",
            detail);

        var measurementCount = await ApiScenarios.CountMeasurementsAsync(_fixture, surveyId);
        Assert.Equal(1, measurementCount);
    }
    [Fact]
    public async Task CompleteSurvey_WithoutMeasurements_ReturnsBadRequest()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var response = await ApiScenarios.CompleteSurveyAsync(clientAdmin, surveyId);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());

        var detail = document.RootElement.GetProperty("detail").GetString();

        Assert.Equal(
            "Não é possível concluir um levantamento sem medições.",
            detail);
    }


    [Fact]
    public async Task ReceiveMeasurements_ConcurrentlyWithSameBatch_DoesNotCreateDuplicates()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var clientAdmin = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(clientAdmin);
        var surveyId = await ApiScenarios.CreateSurveyAsync(clientAdmin, reservoirId);

        using var deviceClient = await helper.CreateDeviceClientAsync();

        const int measurementBatchSize = 101;

        var ids = Enumerable.Range(0, measurementBatchSize)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var jsonPayload = ApiScenarios.BuildMeasurementsJson(
            ids,
            DateTimeOffset.Parse("2026-12-01T12:10:00Z"));

        var tasks = Enumerable.Range(0, 8)
            .Select(_ => ApiScenarios.SendMeasurementsAsync(
                deviceClient,
                surveyId,
                jsonPayload))
            .ToArray();

        var responses = await Task.WhenAll(tasks);


        try
        {
            Assert.All(responses, response =>
                Assert.Contains(
                    response.StatusCode,
                    new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));

            Assert.Contains(responses, response =>
                response.StatusCode == HttpStatusCode.OK);

            var acceptedIds = new List<Guid>();

            foreach (var response in responses.Where(r =>
                         r.StatusCode == HttpStatusCode.OK))
            {
                using var document = await JsonDocument.ParseAsync(
                    await response.Content.ReadAsStreamAsync());

                var accepted = document.RootElement.GetProperty("accepted");

                var currentAcceptedIds = accepted
                    .EnumerateArray()
                    .Select(item => item.GetGuid())
                    .ToArray();

                acceptedIds.AddRange(currentAcceptedIds);
            }

            // Cada ID deve ter sido aceito exatamente uma vez.
            Assert.Equal(measurementBatchSize, acceptedIds.Count);

            // Todos os IDs originais devem estar entre os aceitos.
            Assert.Equal(
                ids.ToHashSet(),
                acceptedIds.ToHashSet());

            // Nenhum ID pode ter sido aceito mais de uma vez.
            Assert.Equal(
                acceptedIds.Count,
                acceptedIds.Distinct().Count());

            var measurementCount = await ApiScenarios.CountMeasurementsAsync(
                _fixture,
                surveyId);

            Assert.Equal(measurementBatchSize, measurementCount);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

}
