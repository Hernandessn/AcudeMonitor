using MediatR;

namespace AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

public record CompleteSurveyCommand(
    Guid SurveyId,
    DateTimeOffset CompletedAt
) : IRequest<CompleteSurveyResponse>;
