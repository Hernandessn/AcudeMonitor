using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Surveys.Queries.GetMeasurements;

public sealed record GetMeasurementsQuery(
    Guid SurveyId,
    int PageSize = 100,
    string? Cursor = null
) : IRequest<PageResult<MeasurementDto>>;