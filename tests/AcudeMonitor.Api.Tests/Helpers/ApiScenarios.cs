using AcudeMonitor.Api.Contracts.Surveys;
using AcudeMonitor.Api.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests.Helpers;

public static class ApiScenarios
{
    public static async Task<Guid> CreateReservoirAsync(HttpClient client)
    {

        string jsonPayload = """
        {
            "name": "Reservatório do Helper",
            "outline": [
                { "latitude": 10, "longitude": 20 },
                { "latitude": 11, "longitude": 21 },
                { "latitude": 12, "longitude": 20 }
            ],
            "notes": "Reservatório criado pelo helper"
        }
        """;

        using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.PostAsync("/api/reservoirs", content);

        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Erro ao criar reservatório: {(int)response.StatusCode} - {error}");
        }

        string responseContent = await response.Content.ReadAsStringAsync();

        using JsonDocument document = JsonDocument.Parse(responseContent);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }
    public static async Task<Guid> CreateSurveyAsync(HttpClient client, Guid reservoirId)
    {
        string jsonPayload = $$"""
        {
            "reservoirId": "{{reservoirId.ToString("D")}}",
            "startedAt": "2026-12-01T12:00:00Z",
            "equipment": "Equipamento de integração",
            "observations": "Levantamento criado pelo helper"
        }
        """;

        using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await client.PostAsync("/api/surveys", content);
        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync();

            throw new InvalidOperationException(
                $"Erro ao criar levantamento: {(int)response.StatusCode} - {error}");
        }

        string responseContent = await response.Content.ReadAsStringAsync();

        using JsonDocument document = JsonDocument.Parse(responseContent);
        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    public static string BuildMeasurementsJson(IEnumerable<Guid> ids, DateTimeOffset measuredAt)
    {
        var measurements = new List<MeasurementRequest>();
        foreach (var id in ids)
        {
            var measurement = new MeasurementRequest
            {
                Id = id,
                Latitude = -5.09,
                Longitude = -42.80,
                DepthMeters = 5,
                TemperatureC = 28,
                TurbidityNtu = 12,
                MeasuredAt = measuredAt
            };

            measurements.Add(measurement);
        }

        var payload = new
        {
            measurements
        };

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });
    }
    public static async Task<HttpResponseMessage> SendMeasurementsAsync(HttpClient client, Guid surveyId, string jsonPayload)
    {
        using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync($"/api/surveys/{surveyId}/measurements", content);
        return response;
    }
    public static async Task<HttpResponseMessage> CompleteSurveyAsync(HttpClient client, Guid surveyId)
    {
        string jsonPayload = """
        {
            "completedAt": "2026-12-01T13:00:00Z"
        }
        """;

        using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync($"/api/surveys/{surveyId}/complete", content);
        return response;
    }
    public static async Task<int> CountMeasurementsAsync(ApiFixture fixture, Guid surveyId)
    {
        await using var context = fixture.CreateContext();
        var count = await context.Surveys
            .Where(s => s.Id == surveyId)
            .SelectMany(s => s.Measurements)
            .CountAsync();

        return count;
    }
}
