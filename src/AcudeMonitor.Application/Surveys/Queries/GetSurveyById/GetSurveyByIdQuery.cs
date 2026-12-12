using AcudeMonitor.Application.Surveys.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Queries.GetSurveyById;

public sealed record GetSurveyByIdQuery(
    Guid SurveyId
) : IRequest<SurveyDto>;