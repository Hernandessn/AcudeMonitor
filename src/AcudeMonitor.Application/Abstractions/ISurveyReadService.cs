using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;

namespace AcudeMonitor.Application.Abstractions;

public interface ISurveyReadService
{
    Task<SurveyDto?> GetSurveyByIdAsync(
        Guid surveyId,
        CancellationToken cancellationToken = default);

    Task<PageResult<MeasurementDto>?> GetMeasurementsAsync(
        Guid surveyId,
        int pageSize,
        string? cursor,
        CancellationToken cancellationToken = default);
}