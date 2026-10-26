
using AcudeMonitor.Application.Surveys.Commands.StartSurvey;
using FluentValidation.TestHelper;

namespace AcudeMonitor.Application.Tests.Surveys;

public class StartSurveyCommandValidatorTests
{
    private readonly StartSurveyCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveErrors()
    {
        var command = CreateValidCommand();

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyReservoirId_ShouldHaveError()
    {
        var command = CreateValidCommand() with
        {
            ReservoirId = Guid.Empty
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.ReservoirId);
    }

    [Fact]
    public void Validate_DefaultStartedAt_ShouldHaveError()
    {
        var command = CreateValidCommand() with
        {
            StartedAt = default
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.StartedAt);
    }

    [Fact]
    public void Validate_EquipmentExceeding100Characters_ShouldHaveError()
    {
        var command = CreateValidCommand() with
        {
            Equipment = new string('A', 101)
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Equipment);
    }

    [Fact]
    public void Validate_ObservationsExceeding1000Characters_ShouldHaveError()
    {
        var command = CreateValidCommand() with
        {
            Observations = new string('A', 1001)
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Observations);
    }

    private static StartSurveyCommand CreateValidCommand()
    {
        return new StartSurveyCommand(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "GPS",
            "Levantamento inicial");
    }
}