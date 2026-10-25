namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public record MeasurementInput(
    Guid Id,
    double Latitude,
    double Longitude,
    double DepthMeters,
    double? TemperatureC,
    double? TurbidityNtu,
    DateTimeOffset MeasuredAt
);