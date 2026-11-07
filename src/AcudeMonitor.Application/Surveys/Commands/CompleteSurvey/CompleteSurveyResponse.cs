using AcudeMonitor.Domain.Enums;

namespace AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

public record CompleteSurveyResponse(
    Guid SurveyId,
    SurveyStatus Status,
    DateTimeOffset CompletedAt
);