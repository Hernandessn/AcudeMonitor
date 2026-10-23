using AcuideMonitor.Domain.Exceptions;
using AcuideMonitor.Domain.ValueObjects;

namespace AcuideMonitor.Domain.Tests;

public class CoordinateTests
{
    [Fact]
    public void Latitude_AboveLimit_ShouldThrowDomainException()
    {
        // Arrange
        double latitude = 91;
        double longitude = 0;

        // Act + Assert 
        Assert.Throws<DomainException>(() => new Coordinate(latitude, longitude));
    }
    [Fact]
    public void Latitude_NaN_ShouldThrowDomainException()
    {
        // Arrange
        double latitude = double.NaN;
        double longitude = 0;

        // Act + Assert
        Assert.Throws<DomainException>(() => new Coordinate(latitude, longitude));
    }
    [Fact]
    public void Longitude_NaN_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => new Coordinate(90, double.NaN));
    }
    [Fact]
    public void Longitude_Infinite_ShouldThrowDomainException()
    {
        // Arrange
        double latitude = 90;
        double longitude = double.PositiveInfinity;

        // Act + Assert
        Assert.Throws<DomainException>(() => new Coordinate(latitude, longitude));
    }
    [Fact]
    public void Latitude_Infinite_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => new Coordinate(double.PositiveInfinity, 0));
    }
    [Fact]
    public void ValidCoordinate_ShouldCreateObjectCorrectly()
    {
        // Arrange
        double latitude = 90;
        double longitude = 0;

        // Act
        var coordinate = new Coordinate(latitude, longitude);

        // Assert
        Assert.Equal(latitude, coordinate.Latitude);
        Assert.Equal(longitude, coordinate.Longitude);
    }
    [Fact]
    public void Latitude_BelowLimit_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() => new Coordinate(-91, 0));
    }
    [Theory]
    [InlineData(181)]
    [InlineData(-181)]
    public void Longitude_OutOfRange_ShouldThrowDomainException(double longitude)
    {
        Assert.Throws<DomainException>(() =>
            new Coordinate(90, longitude));
    }
    [Theory]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    public void Boundaries_ShouldBeAccepted(double latitude, double longitude)
    {
        var coordinate = new Coordinate(latitude, longitude);

        Assert.Equal(latitude, coordinate.Latitude);
        Assert.Equal(longitude, coordinate.Longitude);
    }
}
