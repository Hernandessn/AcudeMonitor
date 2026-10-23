using AcuideMonitor.Domain.Exceptions;
using AcuideMonitor.Domain.ValueObjects;

namespace AcuideMonitor.Domain.Tests;

public class DepthTests
{
    [Fact]
    public void NegativeDepth_ShouldThrowDomainException()
    {
        // Arrange
        double meters = -1;

        // Act + Assert
        Assert.Throws<DomainException>(() => new Depth(meters));
    }
    [Fact]
    public void NaNDepth_ShouldThrowDomainException()
    {
        // Arrange
        double meters = double.NaN;

        // Act + Assert
        Assert.Throws<DomainException>(() => new Depth(meters));
    }
    [Fact]
    public void ValidDepth_ShouldCreateObjectCorrectly()
    {
        // Arrange
        double meters = 100;

        // Act
        var depth = new Depth(meters);

        // Assert
        Assert.Equal(meters, depth.Meters);
    }
    [Fact]
    public void ZeroDepth_ShouldBeAccepted()
    {
        double meters = 0;

        var depth = new Depth(meters);

        Assert.Equal(0, depth.Meters);
    }
    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InfiniteDepth_ShouldThrowDomainException(double meters)
    {
        // Act + Assert
        Assert.Throws<DomainException>(() => new Depth(meters));
    }
}
