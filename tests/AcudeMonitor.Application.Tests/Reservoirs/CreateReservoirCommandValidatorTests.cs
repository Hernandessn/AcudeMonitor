using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;

namespace AcudeMonitor.Application.Tests.Reservoirs;

public class CreateReservoirCommandValidatorTests
{
    [Fact]
    public void Validate_EmptyName_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21),
            new CoordinateInput(12, 20)
        };
        var command = new CreateReservoirCommand("", outline, null);

        var result = validator.Validate(command);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateReservoirCommand.Name));
    }
    [Fact]
    public void Validate_OutlineWithTwoPoints_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21)
        };
        var command = new CreateReservoirCommand("Açude Exemplo", outline, null);

        var result = validator.Validate(command);
        Assert.False(result.IsValid);
    }
    [Fact]
    public void Validate_LatitudeAboveMaximum_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(91, 21),
            new CoordinateInput(12, 20)
        };
        var command = new CreateReservoirCommand("Açude Exemplo", outline, null);

        var result = validator.Validate(command);
        Assert.Contains(result.Errors, error => error.PropertyName == "Outline[1].Latitude");
    }
    [Fact]
    public void Validate_LongitudeAboveMaximum_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 181),
            new CoordinateInput(12, 20)
        };
        var command = new CreateReservoirCommand("Açude Exemplo", outline, null);

        var result = validator.Validate(command);
        Assert.Contains(result.Errors, error => error.PropertyName == "Outline[1].Longitude");
    }
    [Fact]
    public void Validate_NameExceedingMaximumLength_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21),
            new CoordinateInput(12, 20)
        };
        var name = new string('a', 101);
        var command = new CreateReservoirCommand(name, outline, null);

        var result = validator.Validate(command);
        Assert.Contains(result.Errors, error =>
            error.PropertyName == nameof(CreateReservoirCommand.Name));
    }
    [Fact]
    public void Validate_ValidCommand_ReturnsValid()
    {
        var validator = new CreateReservoirCommandValidator();
        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21),
            new CoordinateInput(12, 20)
        };
        var command = new CreateReservoirCommand("Açude Exemplo", outline, "Notas");

        var result = validator.Validate(command);
        Assert.True(result.IsValid);
    }
    [Fact]
    public void Validate_NameWithExactly100Characters_ReturnsValid()
    {
        var validator = new CreateReservoirCommandValidator();

        var outline = new List<CoordinateInput>
    {
        new CoordinateInput(10, 20),
        new CoordinateInput(11, 21),
        new CoordinateInput(12, 20)
    };

        var name = new string('a', 100);
        var command = new CreateReservoirCommand(name, outline);

        var result = validator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_LatitudeAtMaximum_ReturnsValid()
    {
        var validator = new CreateReservoirCommandValidator();

        var outline = new List<CoordinateInput>
    {
        new CoordinateInput(10, 20),
        new CoordinateInput(90, 21),
        new CoordinateInput(12, 20)
    };

        var command = new CreateReservoirCommand("Açude Exemplo", outline);

        var result = validator.Validate(command);

        Assert.DoesNotContain(
            result.Errors,
            error => error.PropertyName == "Outline[1].Latitude");
    }

    [Fact]
    public void Validate_LongitudeAtMinimum_ReturnsValid()
    {
        var validator = new CreateReservoirCommandValidator();

        var outline = new List<CoordinateInput>
    {
        new CoordinateInput(10, 20),
        new CoordinateInput(11, -180),
        new CoordinateInput(12, 20)
    };

        var command = new CreateReservoirCommand(
            "Açude Exemplo",
            outline);

        var result = validator.Validate(command);

        Assert.DoesNotContain(
            result.Errors,
            error => error.PropertyName == "Outline[1].Longitude");
    }

    [Fact]
    public void Validate_NullOutline_ReturnsInvalid()
    {
        var validator = new CreateReservoirCommandValidator();

        var command = new CreateReservoirCommand(
            "Açude Exemplo",
            null!);

        var result = validator.Validate(command);

        Assert.Contains(
            result.Errors,
            error => error.PropertyName ==
                nameof(CreateReservoirCommand.Outline));
    }

}
