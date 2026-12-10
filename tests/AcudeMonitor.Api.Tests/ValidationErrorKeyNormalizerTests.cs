
using AcudeMonitor.Api.Validation;

namespace AcudeMonitor.Api.Tests;

public class ValidationErrorKeyNormalizerTests
{
    [Theory]
    [InlineData("Measurements[0].Latitude", "measurements[0].latitude")]
    [InlineData("outline[0].latitude", "outline[0].latitude")]
    [InlineData("$.startedAt", "startedAt")]
    [InlineData("$", "$")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("Measurements[10].DepthMeters", "measurements[10].depthMeters")]
    [InlineData("A.B", "a.b")]
    public void Normalize_ReturnsExpectedKey(string? input, string expected)
    {
        var result = ValidationErrorKeyNormalizer.Normalize(input);

        Assert.Equal(expected, result);
    }
}
