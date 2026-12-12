
using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;

namespace AcudeMonitor.Application.Tests.Fakes;

public sealed class FakeSurveyReadService : ISurveyReadService
{
    public PageResult<MeasurementDto>? MeasurementsToReturn { get; set; }
    public Guid? LastMeasurementsSurveyId { get; private set; }
    public int? LastPageSize { get; private set; }
    public string? LastCursor { get; private set; }
    public SurveyDto? SurveyToReturn { get; set; }

    public Guid? LastRequestedSurveyId { get; private set; }

    public Task<SurveyDto?> GetSurveyByIdAsync(
        Guid surveyId,
        CancellationToken cancellationToken = default)
    {
        LastRequestedSurveyId = surveyId;

        return Task.FromResult(SurveyToReturn);
    }

    public Task<PageResult<MeasurementDto>?> GetMeasurementsAsync(
        Guid surveyId,
        int pageSize,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        LastMeasurementsSurveyId = surveyId;
        LastPageSize = pageSize;
        LastCursor = cursor;

        return Task.FromResult(MeasurementsToReturn);
    }
}
