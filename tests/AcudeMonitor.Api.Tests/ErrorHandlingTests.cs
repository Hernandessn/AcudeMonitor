using AcudeMonitor.Api.Tests.Fakes;
using AcudeMonitor.Api.Tests.Fixtures;
using AcudeMonitor.Api.Tests.Helpers;
using AcudeMonitor.Application.Abstractions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Text;
using System.Text.Json;

namespace AcudeMonitor.Api.Tests;

[Collection("ApiMySqlCollection")]
public class ErrorHandlingTests
{
    private readonly ApiFixture _fixture;
    public ErrorHandlingTests(ApiFixture fixture)
    {
        _fixture = fixture;
    }

    private WebApplicationFactory<Program> CreateFactoryWithThrowingRepository()
    {
        return _fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ISurveyRepository>();

                services.AddSingleton<
                    ISurveyRepository,
                    ThrowingSurveyRepository>();
            });
        });
    }

    private WebApplicationFactory<Program> CreateFactoryWithDuplicateKeyRepository()
    {
        return _fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ISurveyRepository>();

                services.AddSingleton<
                    ISurveyRepository,
                    DuplicateKeySurveyRepository>();
            });
        });
    }


    [Fact]
    public async Task CreateSurvey_WithMalformedJson_ReturnsBadRequest()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();

        using var content = new StringContent(
            """{"reservoirId":""",
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(
            "/api/surveys",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");
        var reservoirIdErrors = errors.GetProperty("reservoirId");

        Assert.Equal(
            "O valor informado possui um formato ou tipo inválido.",
            reservoirIdErrors[0].GetString());

        Assert.DoesNotContain(
            "BytePositionInLine",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "LineNumber",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "Expected depth",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "System.Text.Json",
            responseBody,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateSurvey_WithMalformedRootJson_ReturnsBadRequestWithoutExposingTechnicalDetails()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();

        using var content = new StringContent(
        "{",
        Encoding.UTF8,
        "application/json");

        using var response = await client.PostAsync(
            "/api/surveys",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty("body", out var bodyErrors));

        Assert.Equal(
            "O corpo da requisição contém um JSON inválido.",
            bodyErrors[0].GetString());

        Assert.DoesNotContain("System.Text.Json", responseBody);
        Assert.DoesNotContain("JsonException", responseBody);
        Assert.DoesNotContain("BytePositionInLine", responseBody);
        Assert.DoesNotContain("LineNumber", responseBody);
    }

    [Fact]
    public async Task CreateSurvey_WithoutBody_ReturnsBadRequestWithPortugueseMessage()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();

        using var content = new StringContent(
            string.Empty,
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(
            "/api/surveys",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");

        var bodyErrors = errors.GetProperty("body");

        Assert.Equal(
            "O corpo da requisição é obrigatório ou contém um JSON inválido.",
            bodyErrors[0].GetString());
    }

    [Theory]
    [InlineData(
    "/api/surveys/00000000-0000-0000-0000-000000000000/measurements",
    """{"measurements":[null]}""",
    "measurements[0]",
    true)]
    [InlineData(
    "/api/reservoirs",
    """{"outline":null}""",
    "outline",
    false)]
    [InlineData(
    "/api/reservoirs",
    """{"outline":[null,null,null]}""",
    "outline[0]",
    false)]
    public async Task Post_WithNullElements_ReturnsBadRequest(
    string endpoint,
    string json,
    string expectedErrorKey,
    bool useDevice)
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);

        using var client = useDevice
            ? await helper.CreateDeviceClientAsync()
            : await helper.CreateAdminClientAsync();

        using var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(endpoint, content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(
            errors.TryGetProperty(expectedErrorKey, out _),
            $"A resposta deveria conter a chave '{expectedErrorKey}'. Corpo recebido: {responseBody}");
    }

    [Fact]
    public async Task ReceiveMeasurements_WhenUnexpectedExceptionOccurs_DoesNotExposeInternalDetails()
    {
        await using var factory = CreateFactoryWithThrowingRepository();

        var helper = new AuthenticatedClientHelper(factory);

        using var client = await helper.CreateDeviceClientAsync();

        using var content = new StringContent(
            """
        {
            "measurements": [
                {
                    "id": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                    "latitude": 10.0,
                    "longitude": 20.0,
                    "depthMeters": 5.0,
                    "temperatureC": 25.0,
                    "turbidityNtu": 3.0,
                    "measuredAt": "2026-12-01T12:10:00Z"
                }
            ]
        }
        """,
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(
            "/api/surveys/11111111-1111-1111-1111-111111111111/measurements",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var root = document.RootElement;

        Assert.Equal(
            "Ocorreu um erro inesperado. Tente novamente mais tarde.",
            root.GetProperty("detail").GetString());
        Assert.DoesNotContain(
            "segredo-interno-xyz",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "InvalidOperationException",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            " at ",
            responseBody,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateReservoir_WithMissingCoordinateLatitude_ReturnsBadRequestWithExpectedMessage()
    {
        var helper = new AuthenticatedClientHelper(_fixture.Factory);
        using var client = await helper.CreateAdminClientAsync();

        using var content = new StringContent(
            """
        {
            "name": "Reservatório de teste",
            "outline": [
                { "longitude": -42.80 },
                { "latitude": -5.10, "longitude": -42.70 },
                { "latitude": -5.20, "longitude": -42.60 }
            ]
        }
        """,
            Encoding.UTF8,
            "application/json");

        using var response = await client.PostAsync(
            "/api/reservoirs",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(
            errors.TryGetProperty(
                "outline[0].latitude",
                out var latitudeErrors),
            $"A resposta deveria conter o erro da latitude. Corpo: {responseBody}");

        Assert.Equal(
            "O campo 'latitude' é obrigatório.",
            latitudeErrors[0].GetString());

        Assert.DoesNotContain("System.Text.Json", responseBody);
        Assert.DoesNotContain("JsonException", responseBody);
    }

    [Fact]
    public async Task CreateSurvey_WhenDuplicateKeyOccurs_ReturnsConflictWithoutExposingInternalDetails()
    {
        await using var factory = CreateFactoryWithDuplicateKeyRepository();

        var helper = new AuthenticatedClientHelper(factory);

        using var client = await helper.CreateAdminClientAsync();

        var reservoirId = await ApiScenarios.CreateReservoirAsync(client);

        using var content = new StringContent(
        $$"""
        {
            "reservoirId": "{{reservoirId:D}}",
            "startedAt": "2026-12-01T12:00:00Z",
            "equipment": "GPS de teste",
            "observations": "Teste de conflito"
        }
        """,
                Encoding.UTF8,
                "application/json");

        using var response = await client.PostAsync(
            "/api/surveys",
            content);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var document = JsonDocument.Parse(responseBody);

        var root = document.RootElement;

        Assert.Equal("Conflict", root.GetProperty("title").GetString());

        Assert.Equal(
            "Já existe um registro com os dados informados.",
            root.GetProperty("detail").GetString());

        Assert.Equal(
            (int)HttpStatusCode.Conflict,
            root.GetProperty("status").GetInt32());

        Assert.DoesNotContain(
            "segredo-duplicidade-xyz",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "duplicate entry",
            responseBody,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "DuplicateKeyException",
            responseBody,
            StringComparison.OrdinalIgnoreCase);
    }

}