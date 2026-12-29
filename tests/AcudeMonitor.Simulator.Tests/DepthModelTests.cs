using AcudeMonitor.Simulator.World;

namespace AcudeMonitor.Simulator.Tests;

public class DepthModelTests
{
    private const double MarginWidth = 20;

    private static readonly GaussianBasin CentralBasin = new(new LocalPoint(50, 50), peakDepth: 4, sigma: 30);

    private static ReservoirOutline Square() => new(
    [
        new LocalPoint(0, 0),
        new LocalPoint(100, 0),
        new LocalPoint(100, 100),
        new LocalPoint(0, 100),
    ]);

    private static DepthModel Model(params GaussianBasin[] basins) => new(Square(), basins, MarginWidth);

    [Theory]
    [InlineData(150, 50)]
    [InlineData(0, 50)]
    public void DepthAt_OutsideOrOnShore_ReturnsZero(double x, double y)
    {
        var depth = Model(CentralBasin).DepthAt(new LocalPoint(x, y));

        Assert.Equal(0, depth, precision: 9);
    }

    [Fact]
    public void DepthAt_Center_ReturnsPeakDepth()
    {
        var depth = Model(CentralBasin).DepthAt(new LocalPoint(50, 50));

        Assert.Equal(4, depth, precision: 9);
    }

    [Fact]
    public void DepthAt_HalfMargin_ReturnsHalfOfBasinDepth()
    {
        // 10 m from the shore and 40 m from the basin center.
        var expected = 0.5 * 4 * Math.Exp(-(40.0 * 40.0) / (2 * 30.0 * 30.0));

        var depth = Model(CentralBasin).DepthAt(new LocalPoint(10, 50));

        Assert.Equal(expected, depth, precision: 9);
    }

    [Fact]
    public void DepthAt_TwoBasins_AddsBoth()
    {
        var other = new GaussianBasin(new LocalPoint(50, 50), peakDepth: 1.5, sigma: 10);

        var depth = Model(CentralBasin, other).DepthAt(new LocalPoint(50, 50));

        Assert.Equal(5.5, depth, precision: 9);
    }

    [Fact]
    public void Constructor_ZeroMargin_Throws()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new DepthModel(Square(), [CentralBasin], 0));

        Assert.Equal("marginWidth", exception.ParamName);
    }

    [Theory]
    [InlineData(0, 10, "peakDepth")]
    [InlineData(4, 0, "sigma")]
    public void GaussianBasin_NonPositiveValue_Throws(double peakDepth, double sigma, string parameter)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new GaussianBasin(new LocalPoint(0, 0), peakDepth, sigma));

        Assert.Equal(parameter, exception.ParamName);
    }
}
