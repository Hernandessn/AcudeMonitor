using AcudeMonitor.Simulator.World;

namespace AcudeMonitor.Simulator.Tests;

public class VolumeCalculatorTests
{
    private static ReservoirOutline Square() => new(
    [
        new LocalPoint(0, 0),
        new LocalPoint(100, 0),
        new LocalPoint(100, 100),
        new LocalPoint(0, 100),
    ]);

    private static ReservoirOutline LShape() => new(
    [
        new LocalPoint(0, 0),
        new LocalPoint(100, 0),
        new LocalPoint(100, 50),
        new LocalPoint(50, 50),
        new LocalPoint(50, 100),
        new LocalPoint(0, 100),
    ]);

    [Theory]
    [InlineData(10)]
    [InlineData(7)] // does not divide 100: cells must be resized
    public void Calculate_ConstantDepthOnSquare_ReturnsAreaTimesDepth(double cellSize)
    {
        var volume = VolumeCalculator.Calculate(_ => 2, 0, 0, 100, 100, cellSize);

        Assert.Equal(20000, volume, precision: 6);
    }

    [Fact]
    public void Calculate_ConstantDepthOnLShape_IgnoresTheNotch()
    {
        var outline = LShape();

        var volume = VolumeCalculator.Calculate(
            point => outline.Contains(point) ? 2 : 0, 0, 0, 100, 100, cellSize: 10);

        Assert.Equal(15000, volume, precision: 6);
    }

    [Fact]
    public void Calculate_GaussianOnLargeRectangle_MatchesAnalyticVolume()
    {
        var basin = new GaussianBasin(new LocalPoint(0, 0), peakDepth: 4, sigma: 10);
        var expected = 2 * Math.PI * 4 * 10 * 10;

        // Six sigmas on each side: the tail left out is negligible.
        var volume = VolumeCalculator.Calculate(basin.DepthAt, -60, -60, 60, 60, cellSize: 1);

        Assert.InRange(volume, expected * (1 - 1e-6), expected * (1 + 1e-6));
    }

    [Fact]
    public void Calculate_DepthModelWithHalfCellSize_Converges()
    {
        var basin = new GaussianBasin(new LocalPoint(50, 50), peakDepth: 4, sigma: 30);
        var model = new DepthModel(Square(), [basin], marginWidth: 20);

        var coarse = VolumeCalculator.Calculate(model.DepthAt, 0, 0, 100, 100, cellSize: 2);
        var fine = VolumeCalculator.Calculate(model.DepthAt, 0, 0, 100, 100, cellSize: 1);

        Assert.True(Math.Abs(coarse - fine) / fine < 0.01, $"coarse={coarse} fine={fine}");
    }

    [Fact]
    public void Calculate_ZeroCellSize_Throws()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => VolumeCalculator.Calculate(_ => 1, 0, 0, 10, 10, 0));

        Assert.Equal("cellSize", exception.ParamName);
    }
}
