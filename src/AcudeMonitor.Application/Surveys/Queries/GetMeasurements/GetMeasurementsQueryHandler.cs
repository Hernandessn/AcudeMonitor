using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Queries.GetMeasurements;

public sealed class GetMeasurementsQueryHandler
    : IRequestHandler<
        GetMeasurementsQuery,
        PageResult<MeasurementDto>>
{
    private readonly ISurveyReadService _surveyReadService;

    public GetMeasurementsQueryHandler(
        ISurveyReadService surveyReadService)
    {
        _surveyReadService = surveyReadService;
    }

    public async Task<PageResult<MeasurementDto>> Handle(
        GetMeasurementsQuery query,
        CancellationToken cancellationToken)
    {
        var page = await _surveyReadService.GetMeasurementsAsync(
            query.SurveyId,
            query.PageSize,
            string.IsNullOrEmpty(query.Cursor) ? null : query.Cursor,
            cancellationToken);

        if (page is null)
        {
            throw new NotFoundException(
                $"Survey with ID '{query.SurveyId}' was not found.");
        }

        return page;
    }
}