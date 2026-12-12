using AcudeMonitor.Domain.Enums;

namespace AcudeMonitor.Application.Surveys.Queries.Dtos;

public sealed record SurveyDto(
    Guid Id,
    Guid ReservoirId,
    SurveyStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string? Equipment,
    string? Observations,
    int MeasurementCount
);