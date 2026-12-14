using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class GuidOrderingCompatibilityTests
{
    private readonly MySqlFixture _fixture;

    public GuidOrderingCompatibilityTests(MySqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task MySqlGuidOrdering_MatchesDotNetGuidOrdering_AndSupportsCompareTo()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = new Reservoir(
            "GUID Ordering Test",
            new List<Coordinate>
            {
                new(10, 20),
                new(11, 21),
                new(12, 20),
                new(13, 22)
            },
            null);

        var unitOfWork = new UnitOfWork(context);
        var reservoirRepository =
            new AcudeMonitor.Infrastructure.Persistence.Repositories.ReservoirRepository(context);

        await reservoirRepository.AddAsync(
            reservoir,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var measuredAt = new DateTimeOffset(
            2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        var ids = new[]
        {
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Guid.Parse("00000000-0000-0001-0000-000000000000"),
            Guid.Parse("00000000-0001-0000-0000-000000000000"),
            Guid.Parse("00100000-0000-0000-0000-000000000000")
        };

        var survey = new Survey(
            reservoir.Id,
            measuredAt,
            "GUID ordering test",
            null);

        var measurements = ids.Select(id =>
            new Measurement(
                id,
                new Coordinate(10, 20),
                new Depth(5),
                null,
                null,
                measuredAt));

        survey.AddMeasurements(measurements);

        var surveyRepository =
            new AcudeMonitor.Infrastructure.Persistence.Repositories.SurveyRepository(context);

        await surveyRepository.AddAsync(
            survey,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var mysqlOrderedIds = await context.Set<Measurement>()
            .Where(m => EF.Property<Guid>(m, "SurveyId") == survey.Id)
            .OrderBy(m => m.Id)
            .Select(m => m.Id)
            .ToListAsync();

        var dotNetOrderedIds = ids
            .OrderBy(id => id)
            .ToArray();

        Assert.Equal(dotNetOrderedIds, mysqlOrderedIds);

        var cursorId = dotNetOrderedIds[1];

        var mysqlIdsAfterCursor = await context.Set<Measurement>()
            .Where(m =>
                EF.Property<Guid>(m, "SurveyId") == survey.Id &&
                m.Id.CompareTo(cursorId) > 0)
            .OrderBy(m => m.Id)
            .Select(m => m.Id)
            .ToListAsync();

        var expectedIdsAfterCursor = dotNetOrderedIds
            .Where(id => id.CompareTo(cursorId) > 0)
            .ToArray();

        Assert.Equal(expectedIdsAfterCursor, mysqlIdsAfterCursor);
    }
}
