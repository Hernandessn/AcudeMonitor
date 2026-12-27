using AcudeMonitor.Simulator.Configuration;

namespace AcudeMonitor.Simulator.Tests;

public class SimulatorOptionsValidatorTests
{
    private static CredentialsOptions ValidCredentials() => new()
    {
        Admin = new IdentityCredentials { Username = "admin-test", Secret = "admin-secret" },
        Device = new IdentityCredentials { Username = "device-test", Secret = "device-secret" },
    };

    [Fact]
    public void Validate_ValidInput_ReturnsNoErrors()
    {
        // Arrange 
        var options = new SimulatorOptions
        {
            Headless = true,
            Seed = 42,
            SignalLossRate = 0,
        };
        var credentials = ValidCredentials();

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    public void Validate_InvalidSignalLossRate_ReturnsError(double rate)
    {
        // Arrange 
        var options = new SimulatorOptions
        {
            SignalLossRate = rate
        };
        var credentials = ValidCredentials();

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        var error = Assert.Single(errors);
        Assert.Contains("SignalLossRate", error);
    }
    [Fact]
    public void Validate_ZeroTimeScale_ReturnsError()
    {
        // Arrange 
        var options = new SimulatorOptions
        {
            TimeScale = 0
        };
        var credentials = ValidCredentials();

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        var error = Assert.Single(errors);
        Assert.Contains("TimeScale", error);
    }

    [Fact]
    public void Validate_ZeroSurveyCount_ReturnsError()
    {
        // Arrange 
        var options = new SimulatorOptions
        {
            SurveyCount = 0
        };
        var credentials = ValidCredentials();

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        var error = Assert.Single(errors);
        Assert.Contains("SurveyCount", error);
    }

    [Fact]
    public void Validate_NonHttpUrl_ReturnsError()
    {
        // Arrange 
        var options = new SimulatorOptions
        {
            ApiBaseUrl = "ftp://localhost"
        };
        var credentials = ValidCredentials();

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        var error = Assert.Single(errors);
        Assert.Contains("ApiBaseUrl", error);
    }

    [Fact]
    public void Validate_MissingDeviceSecret_ReturnsError()
    {
        // Arrange 
        var options = new SimulatorOptions();
        var credentials = new CredentialsOptions
        {
            Admin = new IdentityCredentials { Username = "admin-test", Secret = "admin-secret" },
            Device = new IdentityCredentials { Username = "device-test", Secret = "" }
        };

        // Act
        var errors = SimulatorOptionsValidator.Validate(options, credentials);

        // Assert
        var error = Assert.Single(errors);
        Assert.Contains("Credentials:Device", error);
    }
}
