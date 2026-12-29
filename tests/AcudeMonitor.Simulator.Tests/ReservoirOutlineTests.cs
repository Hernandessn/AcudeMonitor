using AcudeMonitor.Simulator.World;

namespace AcudeMonitor.Simulator.Tests;

public class ReservoirOutlineTests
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
        new LocalPoint(0, 100)
    ]);

    private static ReservoirOutline Diamond() => new(
    [
        new LocalPoint(50, 0),
        new LocalPoint(100, 50),
        new LocalPoint(50, 100),
        new LocalPoint(0, 50)
    ]);

    [Fact]
    public void Contains_PointInside_ReturnsTrue()
    {
        // Arrange
        var outline = Square();

        // Act
        var result = outline.Contains(new LocalPoint(50, 50));

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(150.5, 50.2)]
    [InlineData(-10.5, 50.0)]
    [InlineData(50.0, 150.5)]
    [InlineData(50.0, -10.5)]
    public void Contains_PointOutside_ReturnsFalse(double x, double y)
    {
        // Arrange
        var outline = Square();

        // Act
        var result = outline.Contains(new LocalPoint(x, y));

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(100, 50)]
    [InlineData(50, 100)]
    [InlineData(0, 50)]
    public void Contains_PointOnEdge_ReturnsTrue(double x, double y)
    {
        // Arrange
        var outline = Square();

        // Act
        var result = outline.Contains(new LocalPoint(x, y));

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 0)]
    [InlineData(100, 100)]
    [InlineData(0, 100)]
    public void Contains_PointOnVertex_ReturnsTrue(double x, double y)
    {
        // Arrange
        var outline = Square();

        // Act
        var result = outline.Contains(new LocalPoint(x, y));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Contains_PointInNotch_ReturnsFalse()
    {
        // Arrange
        var outline = LShape();

        // Act
        var result = outline.Contains(new LocalPoint(75, 75));

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Contains_RayThroughVertex_ReturnsTrue()
    {
        // Arrange
        var outline = Diamond();

        // Act
        var result = outline.Contains(new LocalPoint(50, 50));

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Constructor_FewerThanThreeVertices_Throws()
    {
        // Arrange
        var points = new List<LocalPoint>
    {
        new(0, 0),
        new(100, 0)
    };

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => new ReservoirOutline(points));

        Assert.Equal("points", exception.ParamName);
    }

    [Fact]
    public void BoundingBox_LShape_ReturnsCorrectBounds()
    {
        // Arrange
        var outline = LShape();

        // Assert
        Assert.Equal(0, outline.MinX);
        Assert.Equal(0, outline.MinY);
        Assert.Equal(100, outline.MaxX);
        Assert.Equal(100, outline.MaxY);
    }

    [Theory]
    [InlineData(50, 50, 50)]
    [InlineData(10, 50, 10)]
    [InlineData(103, 104, 5)]
    public void DistanceToBoundary_ReturnsShortestDistance(double x, double y, double expected)
    {
        var distance = Square().DistanceToBoundary(new LocalPoint(x, y));

        Assert.Equal(expected, distance, precision: 6);
    }
}
