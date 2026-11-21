
using System.Text.RegularExpressions;

namespace AcudeMonitor.Api.Validation;

public static class ValidationErrorKeyNormalizer
{
    public static string Normalize(string? key)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;

        if (key == "$")
            return key;

        key = key.TrimStart('$', '.');

        return Regex.Replace(
            key,
            @"(^|[.\[])([A-Z])",
            match => match.Groups[1].Value +
                     match.Groups[2].Value.ToLowerInvariant());
    }
}
