using AcudeMonitor.Simulator.Navigation;
using AcudeMonitor.Simulator.World;

namespace AcudeMonitor.Simulator.Tests;

public class CoordinateConverterTests
{
    // Approximate origin, only for testing.
    private static readonly GeoPoint Origin = new(-4.83, -42.17);

    [Fact]
    public void ConvertToGeoPoint_1000MetersNorth_ChangesOnlyLatitude()
    {
        // Arrange
        var localPoint = new LocalPoint(0, 1000);

        double expectedLatitude = Origin.Latitude + (1000d / 110574d);

        // Act
        var geoPoint = CoordinateConverter.ConvertToGeoPoint(localPoint, Origin);

        // Assert
        Assert.Equal(expectedLatitude, geoPoint.Latitude, precision: 6);
        Assert.Equal(Origin.Longitude, geoPoint.Longitude, precision: 6);
    }

    [Fact]
    public void ConvertToGeoPoint_1000MetersEast_ChangesOnlyLongitude()
    {
        // Arrange
        var localPoint = new LocalPoint(1000, 0);

        double latitudeRadians = Origin.Latitude * Math.PI / 180;

        double expectedLongitude = Origin.Longitude +
            (1000d / (111320d * Math.Cos(latitudeRadians)));

        // Act
        var geoPoint = CoordinateConverter.ConvertToGeoPoint(localPoint, Origin);

        // Assert
        Assert.Equal(Origin.Latitude, geoPoint.Latitude, precision: 6);
        Assert.Equal(expectedLongitude, geoPoint.Longitude, precision: 6);
    }

    [Fact]
    public void ConvertToLocalPoint_RoundTrip_ReturnsOriginal()
    {
        // Arrange
        var originalLocalPoint = new LocalPoint(325.75, -742.50);

        // Act
        var geoPoint = CoordinateConverter.ConvertToGeoPoint(
            originalLocalPoint, Origin);

        var convertedLocalPoint = CoordinateConverter.ConvertToLocalPoint(
            geoPoint, Origin);

        // Assert
        Assert.Equal(originalLocalPoint.X, convertedLocalPoint.X, precision: 6);
        Assert.Equal(originalLocalPoint.Y, convertedLocalPoint.Y, precision: 6);
    }
}
