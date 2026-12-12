using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Queries.GetSurveyById;

public sealed class GetSurveyByIdQueryHandler
    : IRequestHandler<GetSurveyByIdQuery, SurveyDto>
{
    private readonly ISurveyReadService _surveyReadService;

    public GetSurveyByIdQueryHandler(
        ISurveyReadService surveyReadService)
    {
        _surveyReadService = surveyReadService;
    }

    public async Task<SurveyDto> Handle(
        GetSurveyByIdQuery query,
        CancellationToken cancellationToken)
    {
        var survey = await _surveyReadService.GetSurveyByIdAsync(
            query.SurveyId,
            cancellationToken);

        if (survey is null)
        {
            throw new NotFoundException(
                $"Survey with ID '{query.SurveyId}' was not found.");
        }

        return survey;
    }
}