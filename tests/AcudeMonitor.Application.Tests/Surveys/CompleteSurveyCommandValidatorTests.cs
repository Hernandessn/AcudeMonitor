using AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

namespace AcudeMonitor.Application.Tests.Surveys;

public class CompleteSurveyCommandValidatorTests
{
    private static readonly DateTimeOffset FixedNow =
        new(2026, 11, 20, 16, 0, 0, TimeSpan.FromHours(-3));

    private readonly CompleteSurveyCommandValidator _validator =
        new(new FixedTimeProvider(FixedNow));

    private sealed class FixedTimeProvider(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Validate_ValidCommand_IsValid()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(
                Guid.NewGuid(),
                FixedNow));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_EmptySurveyId_FailsOnSurveyId()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.Empty, FixedNow));

        var error = Assert.Single(result.Errors);
        Assert.Equal(
            nameof(CompleteSurveyCommand.SurveyId),
            error.PropertyName);
    }

    [Fact]
    public void Validate_DefaultCompletedAt_FailsOnCompletedAt()
    {
        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.NewGuid(), default));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(CompleteSurveyCommand.CompletedAt));
    }

    [Fact]
    public void Validate_CompletedAtExactlyFiveMinutesInFuture_IsValid()
    {
        var completedAt = FixedNow.AddMinutes(5);

        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.NewGuid(), completedAt));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_CompletedAtMoreThanFiveMinutesInFuture_Fails()
    {
        var completedAt = FixedNow.AddMinutes(5).AddTicks(1);

        var result = _validator.Validate(
            new CompleteSurveyCommand(Guid.NewGuid(), completedAt));

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(CompleteSurveyCommand.CompletedAt));
    }
}