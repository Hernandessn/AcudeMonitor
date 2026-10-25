using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Exceptions;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Domain.Tests;

public class MeasurementTests
{
    [Fact]
    public void EmptyId_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.Empty,
                new Coordinate(90, 0),
                new Depth(100),
                null,
                null,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void NullPosition_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Measurement(
                Guid.NewGuid(),
                null!,
                new Depth(100),
                null,
                null,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void NullDepth_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                null!,
                null,
                null,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TemperatureNaN_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                double.NaN,
                null,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TemperatureInfinity_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                double.PositiveInfinity,
                null,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TurbidityNaN_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                null,
                double.NaN,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void TurbidityInfinity_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                null,
                double.PositiveInfinity,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void NegativeTurbidity_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                null,
                -1.0,
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void DefaultMeasuredAt_ShouldThrowDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(90, 0),
                new Depth(100),
                null,
                null,
                default));
    }

    [Fact]
    public void ValidMeasurement_ShouldCreateObjectCorrectly()
    {
        var id = Guid.NewGuid();
        var position = new Coordinate(90, 0);
        var depth = new Depth(100);
        double temperatureC = 28.5;
        double turbidityNtu = 12.5;
        var measuredAt = DateTimeOffset.UtcNow;

        var measurement = new Measurement(
            id, position, depth, temperatureC, turbidityNtu, measuredAt);

        Assert.Equal(id, measurement.Id);
        Assert.Equal(position, measurement.Position);
        Assert.Equal(depth, measurement.Depth);
        Assert.Equal(temperatureC, measurement.TemperatureC);
        Assert.Equal(turbidityNtu, measurement.TurbidityNtu);
        Assert.Equal(measuredAt, measurement.MeasuredAt);
        Assert.False(measurement.IsSuspect);
    }

    [Fact]
    public void NullTemperature_ShouldCreateObjectCorrectly()
    {
        var id = Guid.NewGuid();
        var position = new Coordinate(90, 0);
        var depth = new Depth(100);
        double turbidityNtu = 12.5;
        var measuredAt = DateTimeOffset.UtcNow;

        var measurement = new Measurement(
            id, position, depth, null, turbidityNtu, measuredAt);

        Assert.Equal(id, measurement.Id);
        Assert.Equal(position, measurement.Position);
        Assert.Equal(depth, measurement.Depth);
        Assert.Null(measurement.TemperatureC);
        Assert.Equal(turbidityNtu, measurement.TurbidityNtu);
        Assert.Equal(measuredAt, measurement.MeasuredAt);
        Assert.False(measurement.IsSuspect);
    }

    [Fact]
    public void NullTurbidity_ShouldCreateObjectCorrectly()
    {
        var id = Guid.NewGuid();
        var position = new Coordinate(90, 0);
        var depth = new Depth(100);
        double temperatureC = 28.5;
        var measuredAt = DateTimeOffset.UtcNow;

        var measurement = new Measurement(
            id, position, depth, temperatureC, null, measuredAt);

        Assert.Equal(id, measurement.Id);
        Assert.Equal(position, measurement.Position);
        Assert.Equal(depth, measurement.Depth);
        Assert.Equal(temperatureC, measurement.TemperatureC);
        Assert.Null(measurement.TurbidityNtu);
        Assert.Equal(measuredAt, measurement.MeasuredAt);
        Assert.False(measurement.IsSuspect);
    }

    [Fact]
    public void MarkAsSuspect_ShouldSetIsSuspectToTrue()
    {
        var id = Guid.NewGuid();
        var position = new Coordinate(90, 0);
        var depth = new Depth(100);
        double temperatureC = 28.5;
        double turbidityNtu = 12.5;
        var measuredAt = DateTimeOffset.UtcNow;

        var measurement = new Measurement(
            id, position, depth, temperatureC, turbidityNtu, measuredAt);

        measurement.MarkAsSuspect();

        Assert.Equal(id, measurement.Id);
        Assert.Equal(position, measurement.Position);
        Assert.Equal(depth, measurement.Depth);
        Assert.Equal(temperatureC, measurement.TemperatureC);
        Assert.Equal(turbidityNtu, measurement.TurbidityNtu);
        Assert.Equal(measuredAt, measurement.MeasuredAt);
        Assert.True(measurement.IsSuspect);
    }
}
