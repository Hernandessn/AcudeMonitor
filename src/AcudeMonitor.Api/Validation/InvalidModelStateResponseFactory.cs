
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AcudeMonitor.Api.Validation;

public static class InvalidModelStateResponseFactory
{
    public static IActionResult Create(ActionContext context)
    {
        var collectedErrors = new Dictionary<string, List<string>>();

        void AddError(string key, string message)
        {
            if (!collectedErrors.TryGetValue(key, out var messages))
            {
                messages = [];
                collectedErrors[key] = messages;
            }

            if (!messages.Contains(message))
                messages.Add(message);
        }

        static JsonException? FindJsonException(Exception? exception)
        {
            while (exception is not null)
            {
                if (exception is JsonException jsonException)
                    return jsonException;

                exception = exception.InnerException;
            }

            return null;
        }

      

        var hasFieldSpecificJsonError = context.ModelState
            .Any(entry =>
                entry.Key == "$" ||
                entry.Key.StartsWith("$.", StringComparison.Ordinal) ||
                entry.Key.StartsWith("$[", StringComparison.Ordinal));

        foreach (var entry in context.ModelState)
        {
            if (entry.Value is null)
                continue;

            foreach (var modelError in entry.Value.Errors)
            {
                var jsonException = FindJsonException(modelError.Exception);

                if (entry.Key == "$")
                {
                    AddError(
                        "body",
                        "O corpo da requisição contém um JSON inválido.");

                    continue;
                }

                if (entry.Key.StartsWith("$.", StringComparison.Ordinal) ||
                    entry.Key.StartsWith("$[", StringComparison.Ordinal))
                {
                    AddError(
                        ValidationErrorKeyNormalizer.Normalize(entry.Key),
                        "O valor informado possui um formato ou tipo inválido.");

                    continue;
                }

                if (jsonException is not null)
                {
                    AddError(
                        "body",
                        "O corpo da requisição contém um JSON inválido.");

                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Key) ||
                    entry.Key.Equals(
                        "request",
                        StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasFieldSpecificJsonError)
                    {
                        AddError(
                            "body",
                            "O corpo da requisição é obrigatório ou contém um JSON inválido.");
                    }

                    continue;
                }

                var normalizedKey = ValidationErrorKeyNormalizer.Normalize(entry.Key);

                var requiredFieldMatch = Regex.Match(
                    modelError.ErrorMessage ?? string.Empty,
                    @"^The .+ field is required\.$",
                    RegexOptions.IgnoreCase);

                if (requiredFieldMatch.Success)
                {
                    AddError(
                        normalizedKey,
                        $"O campo '{normalizedKey}' é obrigatório.");

                    continue;
                }

                var message = string.IsNullOrWhiteSpace(modelError.ErrorMessage)
                    ? "O valor informado é inválido."
                    : modelError.ErrorMessage;

                AddError(normalizedKey, message);
            }
        }

        if (collectedErrors.Count == 0)
        {
            AddError(
                "body",
                "O corpo da requisição é inválido ou está ausente.");
        }

        var errors = collectedErrors.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.ToArray());

        var problemDetails = new ValidationProblemDetails(errors)
        {
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            Title = "Invalid Request",
            Detail = "Um ou mais campos da requisição são inválidos.",
            Status = StatusCodes.Status400BadRequest,
            Instance = context.HttpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

        return new BadRequestObjectResult(problemDetails);
    }
}
