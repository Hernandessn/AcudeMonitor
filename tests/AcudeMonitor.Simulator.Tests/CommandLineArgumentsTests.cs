using AcudeMonitor.Simulator.Configuration;

namespace AcudeMonitor.Simulator.Tests;

public class CommandLineArgumentsTests
{
    [Fact]
    public void Parse_HeadlessAlone_SetsTrue()
    {
        // Act
        var values = CommandLineArguments.Parse(["--headless"]);

        // Assert
        Assert.Equal("True", values["Simulator:Headless"]);
    }
    [Fact]
    public void Parse_HeadlessBeforeSeed_KeepsBothValues()
    {
        // Act
        var values = CommandLineArguments.Parse(["--headless", "--seed", "7"]);
        
        // Assert
        Assert.Equal("True", values["Simulator:Headless"]);
        Assert.Equal("7", values["Simulator:Seed"]);
    }
    [Fact]
    public void Parse_HeadlessFalse_ConsumesValue()
    {
        // Act
        var values = CommandLineArguments.Parse(["--headless", "False"]);

        // Assert
        Assert.Equal("False", values["Simulator:Headless"]);
    }
    [Fact]
    public void Parse_EqualsSyntax_ReadsValue()
    {
        // Act
        var values = CommandLineArguments.Parse(["--seed=7"]);

        // Assert
        Assert.Equal("7", values["Simulator:Seed"]);
    }
    [Fact]
    public void Parse_UnknownArgument_Throws()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => CommandLineArguments.Parse(["--unknown"]));
        Assert.Equal("Argumento desconhecido: '--unknown'.", exception.Message);
    }
    [Fact]
    public void Parse_MissingValue_Throws()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => CommandLineArguments.Parse(["--seed"]));
        Assert.Equal("Falta o valor do argumento '--seed'.", exception.Message);
    }
}
