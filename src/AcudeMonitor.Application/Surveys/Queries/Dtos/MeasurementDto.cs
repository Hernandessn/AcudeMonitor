namespace AcudeMonitor.Application.Surveys.Queries.Dtos;

public sealed record MeasurementDto(
    Guid Id,
    double Latitude,
    double Longitude,
    double DepthMeters,
    double? TemperatureC,
    double? TurbidityNtu,
    DateTimeOffset MeasuredAt,
    bool IsSuspect
);