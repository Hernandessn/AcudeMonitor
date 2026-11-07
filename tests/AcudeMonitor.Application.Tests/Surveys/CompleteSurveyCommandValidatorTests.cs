using AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

namespace AcudeMonitor.Application.Tests.Surveys;

public class CompleteSurveyCommandValidatorTests
{
    private readonly CompleteSurveyCommandValidator _validator = new();

    private static readonly DateTimeOffset ValidDate =
        new(2026, 11, 6, 13, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Validate_ValidCommand_IsValid()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.NewGuid(), ValidDate));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptySurveyId_FailsOnSurveyId()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.Empty, ValidDate));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(CompleteSurveyCommand.SurveyId), error.PropertyName);
    }

    [Fact]
    public void Validate_DefaultCompletedAt_FailsOnCompletedAt()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.NewGuid(), default));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(CompleteSurveyCommand.CompletedAt), error.PropertyName);
    }
}