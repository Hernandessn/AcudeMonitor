using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using FluentValidation.TestHelper;


namespace AcudeMonitor.Application.Tests.Measurements;

public class ReceiveMeasurementsCommandValidatorTests
{
    private readonly ReceiveMeasurementsCommandValidator _validator = new();

    private static MeasurementInput CreateValidMeasurement()
    {
        return new MeasurementInput(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);
    }

    private static ReceiveMeasurementsCommand CreateValidCommand()
    {
        return new ReceiveMeasurementsCommand(
            Guid.NewGuid(),
            new List<MeasurementInput>
            {
                CreateValidMeasurement()
            });
    }

    [Fact]
    public void Validate_ValidCommand_ReturnsNoErrors()
    {
        var command = CreateValidCommand();

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptySurveyId_ReturnsError()
    {
        var command = CreateValidCommand() with
        {
            SurveyId = Guid.Empty
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.SurveyId);
    }

    [Fact]
    public void Validate_NullMeasurements_ReturnsError()
    {
        var command = CreateValidCommand() with
        {
            Measurements = null!
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Measurements);
    }

    [Fact]
    public void Validate_EmptyMeasurements_ReturnsError()
    {
        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput>()
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Measurements);
    }

    [Fact]
    public void Validate_MoreThan1000Measurements_ReturnsError()
    {
        var measurements = Enumerable
            .Range(0, 1001)
            .Select(_ => CreateValidMeasurement())
            .ToList();

        var command = new ReceiveMeasurementsCommand(
            Guid.NewGuid(),
            measurements);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Measurements);
    }

    [Fact]
    public void Validate_EmptyMeasurementId_ReturnsError()
    {
        var measurement = CreateValidMeasurement() with
        {
            Id = Guid.Empty
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].Id");
    }

    [Theory]
    [InlineData(-91)]
    [InlineData(91)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_InvalidLatitude_ReturnsError(double latitude)
    {
        var measurement = CreateValidMeasurement() with
        {
            Latitude = latitude
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].Latitude");
    }

    [Theory]
    [InlineData(-181)]
    [InlineData(181)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_InvalidLongitude_ReturnsError(double longitude)
    {
        var measurement = CreateValidMeasurement() with
        {
            Longitude = longitude
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].Longitude");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_InvalidDepth_ReturnsError(double depth)
    {
        var measurement = CreateValidMeasurement() with
        {
            DepthMeters = depth
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].DepthMeters");
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_NonFiniteTemperature_ReturnsError(double temperature)
    {
        var measurement = CreateValidMeasurement() with
        {
            TemperatureC = temperature
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].TemperatureC");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Validate_InvalidTurbidity_ReturnsError(double turbidity)
    {
        var measurement = CreateValidMeasurement() with
        {
            TurbidityNtu = turbidity
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].TurbidityNtu");
    }

    [Fact]
    public void Validate_DefaultMeasuredAt_ReturnsError()
    {
        var measurement = CreateValidMeasurement() with
        {
            MeasuredAt = default
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(
            "Measurements[0].MeasuredAt");
    }

    [Fact]
    public void Validate_NullOptionalValues_DoesNotReturnErrors()
    {
        var measurement = CreateValidMeasurement() with
        {
            TemperatureC = null,
            TurbidityNtu = null
        };

        var command = CreateValidCommand() with
        {
            Measurements = new List<MeasurementInput> { measurement }
        };

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
