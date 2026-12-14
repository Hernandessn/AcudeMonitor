using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using AcudeMonitor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcudeMonitor.Infrastructure.Persistence.Services;

public sealed class SurveyReadService : ISurveyReadService
{
    private readonly AppDbContext _dbContext;

    public SurveyReadService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SurveyDto?> GetSurveyByIdAsync(
        Guid surveyId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Surveys
            .AsNoTracking()
            .Where(s => s.Id == surveyId)
            .Select(s => new SurveyDto(
                s.Id,
                s.ReservoirId,
                s.Status,
                s.StartedAt,
                s.CompletedAt,
                s.Equipment,
                s.Observations,
                s.Measurements.Count))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PageResult<MeasurementDto>?> GetMeasurementsAsync(
        Guid surveyId,
        int pageSize,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                 "Page size must be between 1 and 1000.");
        }

        var decodedCursor = !string.IsNullOrEmpty(cursor)
            ? MeasurementCursorCodec.Decode(cursor)
            : null;

        var surveyExists = await _dbContext.Surveys
            .AsNoTracking()
            .AnyAsync(s => s.Id == surveyId, cancellationToken);

        if (!surveyExists)
        {
            return null;
        }

        var query = _dbContext.Set<Measurement>()
            .AsNoTracking()
            .Where(m => EF.Property<Guid>(m, "SurveyId") == surveyId);

        if (decodedCursor is not null)
        {
            var cursorMeasuredAt = decodedCursor.MeasuredAt.UtcDateTime;
            var cursorId = decodedCursor.Id;

            query = query.Where(m =>
                m.MeasuredAt > cursorMeasuredAt ||
                (m.MeasuredAt == cursorMeasuredAt &&
                 m.Id.CompareTo(cursorId) > 0));
        }

        var results = await query
            .OrderBy(m => m.MeasuredAt)
            .ThenBy(m => m.Id)
            .Take(pageSize + 1)
            .Select(m => new MeasurementDto(
                m.Id,
                m.Position.Latitude,
                m.Position.Longitude,
                m.Depth.Meters,
                m.TemperatureC,
                m.TurbidityNtu,
                m.MeasuredAt,
                m.IsSuspect))
            .ToListAsync(cancellationToken);

        var hasNextPage = results.Count > pageSize;

        if (hasNextPage)
        {
            results.RemoveAt(results.Count - 1);
        }

        var nextCursor = hasNextPage
            ? MeasurementCursorCodec.Encode(
                results[^1].MeasuredAt,
                results[^1].Id)
            : null;

        return new PageResult<MeasurementDto>(
            results,
            nextCursor);
    }
}
