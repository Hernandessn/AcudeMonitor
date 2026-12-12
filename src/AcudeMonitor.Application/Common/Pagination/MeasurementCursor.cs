namespace AcudeMonitor.Application.Common.Pagination;

public sealed record MeasurementCursor(
    DateTimeOffset MeasuredAt,
    Guid Id
);