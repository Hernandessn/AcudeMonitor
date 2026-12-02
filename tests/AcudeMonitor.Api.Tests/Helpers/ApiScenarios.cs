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

        response.EnsureSuccessStatusCode();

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
}
