using AcudeMonitor.Domain.Enums;
namespace AcudeMonitor.Application.Surveys.Commands.StartSurvey;

public record StartSurveyResponse(
    Guid Id,
    Guid ReservoirId,
    SurveyStatus Status,
    DateTimeOffset StartedAt
);