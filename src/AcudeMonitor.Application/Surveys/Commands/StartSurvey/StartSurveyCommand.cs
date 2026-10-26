using MediatR;
namespace AcudeMonitor.Application.Surveys.Commands.StartSurvey;
public record StartSurveyCommand(
    Guid ReservoirId,
    DateTimeOffset StartedAt,
    string? Equipment = null,
    string? Observations = null
) : IRequest<StartSurveyResponse>;
