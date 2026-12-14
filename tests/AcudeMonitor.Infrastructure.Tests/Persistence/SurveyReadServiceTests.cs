using AcudeMonitor.Application.Surveys.Queries.Dtos;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Persistence.Services;
using AcudeMonitor.Infrastructure.Tests.Fixtures;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class SurveyReadServiceTests
{
    private readonly MySqlFixture _fixture;

    public SurveyReadServiceTests(MySqlFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task GetSurveyByIdAsync_ReturnsSurveyWithMeasurementCount()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(
            reservoir,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var startedAt = new DateTimeOffset(
            2026, 12, 1, 11, 0, 0, TimeSpan.Zero);

        var survey = new Survey(
            reservoir.Id,
            startedAt,
            "Read service test",
            "Testing measurement count.");

        var measurements = new[]
        {
        CreateMeasurement(
            Guid.NewGuid(),
            new DateTimeOffset(
                2026, 12, 1, 12, 0, 0, TimeSpan.Zero)),

        CreateMeasurement(
            Guid.NewGuid(),
            new DateTimeOffset(
                2026, 12, 1, 12, 1, 0, TimeSpan.Zero))
    };

        survey.AddMeasurements(measurements);

        var completedAt = measurements.Max(m => m.MeasuredAt)
            .AddMinutes(1);

        survey.Complete(completedAt);

        var surveyRepository = new SurveyRepository(context);

        await surveyRepository.AddAsync(
            survey,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var service = new SurveyReadService(readContext);

        var result = await service.GetSurveyByIdAsync(
            survey.Id,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(survey.Id, result.Id);
        Assert.Equal(reservoir.Id, result.ReservoirId);
        Assert.Equal(SurveyStatus.Completed, result.Status);
        Assert.Equal(startedAt, result.StartedAt);
        Assert.Equal(completedAt, result.CompletedAt);
        Assert.Equal("Read service test", result.Equipment);
        Assert.Equal("Testing measurement count.", result.Observations);
        Assert.Equal(2, result.MeasurementCount);
    }

    [Fact]
    public async Task GetSurveyByIdAsync_ReturnsNullWhenSurveyDoesNotExist()
    {
        await using var context = _fixture.CreateContext();

        var service = new SurveyReadService(context);

        var result = await service.GetSurveyByIdAsync(
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetMeasurementsAsync_ReturnsMeasurementsWithAllFields()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(
            reservoir,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var survey = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Read service test",
            null);

        var firstMeasurement = new Measurement(
            Guid.NewGuid(),
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            new DateTimeOffset(
                2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

        var secondMeasurement = new Measurement(
            Guid.NewGuid(),
            new Coordinate(11, 21),
            new Depth(15),
            null,
            null,
            new DateTimeOffset(
                2026, 12, 1, 12, 1, 0, TimeSpan.Zero));

        secondMeasurement.MarkAsSuspect();

        survey.AddMeasurements(new[]
        {
            secondMeasurement,
            firstMeasurement
        });

        var surveyRepository = new SurveyRepository(context);

        await surveyRepository.AddAsync(
            survey,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var service = new SurveyReadService(readContext);

        var result = await service.GetMeasurementsAsync(
            survey.Id,
            pageSize: 10,
            cursor: null,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Null(result.NextCursor);
        Assert.Equal(2, result.Items.Count);

        var firstResult = result.Items[0];

        Assert.Equal(firstMeasurement.Id, firstResult.Id);
        Assert.Equal(10, firstResult.Latitude);
        Assert.Equal(20, firstResult.Longitude);
        Assert.Equal(5, firstResult.DepthMeters);
        Assert.Equal(25.0, firstResult.TemperatureC);
        Assert.Equal(10.0, firstResult.TurbidityNtu);
        Assert.Equal(firstMeasurement.MeasuredAt, firstResult.MeasuredAt);
        Assert.False(firstResult.IsSuspect);

        var secondResult = result.Items[1];

        Assert.Equal(secondMeasurement.Id, secondResult.Id);
        Assert.Equal(11, secondResult.Latitude);
        Assert.Equal(21, secondResult.Longitude);
        Assert.Equal(15, secondResult.DepthMeters);
        Assert.Null(secondResult.TemperatureC);
        Assert.Null(secondResult.TurbidityNtu);
        Assert.Equal(secondMeasurement.MeasuredAt, secondResult.MeasuredAt);
        Assert.True(secondResult.IsSuspect);
    }

    [Fact]
    public async Task GetMeasurementsAsync_ReturnsNullWhenSurveyDoesNotExist()
    {
        await using var context = _fixture.CreateContext();

        var service = new SurveyReadService(context);

        var result = await service.GetMeasurementsAsync(
            Guid.NewGuid(),
            pageSize: 10,
            cursor: null,
            CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetMeasurementsAsync_PaginatesWithoutDuplicatesOrMissingItems()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var survey = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Pagination test",
            null);

        var measurements = Enumerable.Range(0, 7)
            .Select(i => CreateMeasurement(
                Guid.NewGuid(),
                new DateTimeOffset(
                    2026, 12, 1, 12, 0, 0, TimeSpan.Zero).AddMinutes(i)))
            .ToList();

        survey.AddMeasurements(measurements);

        await new SurveyRepository(context)
            .AddAsync(survey, CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();
        var service = new SurveyReadService(readContext);

        var collected = new List<Guid>();
        string? cursor = null;

        do
        {
            var page = await service.GetMeasurementsAsync(
                survey.Id,
                pageSize: 3,
                cursor,
                CancellationToken.None);

            Assert.NotNull(page);

            collected.AddRange(page.Items.Select(m => m.Id));
            cursor = page.NextCursor;

        } while (cursor is not null);

        var expected = measurements
            .OrderBy(m => m.MeasuredAt)
            .ThenBy(m => m.Id)
            .Select(m => m.Id)
            .ToList();

        Assert.Equal(expected, collected);
        Assert.Equal(collected.Count, collected.Distinct().Count());
        Assert.Equal(7, collected.Count);
    }

    [Fact]
    public async Task GetMeasurementsAsync_UsesIdToBreakTiesAcrossPages()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var survey = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Tie pagination test",
            null);

        var measuredAt = new DateTimeOffset(
            2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        var ids = new[]
        {
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Guid.Parse("00000000-0000-0001-0000-000000000000"),
            Guid.Parse("00000000-0001-0000-0000-000000000000"),
            Guid.Parse("00100000-0000-0000-0000-000000000000"),
            Guid.Parse("10000000-0000-0000-0000-000000000000"),
            Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("12345678-9abc-def0-1234-56789abcdef0"),
            Guid.Parse("87654321-cba9-0fed-fedc-ba9876543210"),
            Guid.Parse("00000001-0000-0000-0000-000000000000"),
            Guid.Parse("00000100-0000-0000-0000-000000000000"),
            Guid.Parse("00010000-0000-0000-0000-000000000000")
        };

        survey.AddMeasurements(ids
            .Select(id => CreateMeasurement(id, measuredAt)));

        await new SurveyRepository(context)
            .AddAsync(survey, CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();
        var service = new SurveyReadService(readContext);

        var actualIds = new List<Guid>();
        string? cursor = null;

        do
        {
            var page = await service.GetMeasurementsAsync(
                survey.Id, 2, cursor, CancellationToken.None);

            Assert.NotNull(page);

            actualIds.AddRange(page.Items.Select(m => m.Id));
            cursor = page.NextCursor;

        } while (cursor is not null);

        var expectedIds = ids.OrderBy(id => id).ToList();

        Assert.Equal(expectedIds, actualIds);
    }


    [Fact]
    public async Task GetMeasurementsAsync_PreservesMicrosecondPrecisionAcrossPages()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var survey = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Microsecond precision test",
            null);

        var baseTime = new DateTimeOffset(
            2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        var measurements = new[]
        {
        CreateMeasurement(Guid.NewGuid(), baseTime.AddTicks(10)),
        CreateMeasurement(Guid.NewGuid(), baseTime.AddTicks(20)),
        CreateMeasurement(Guid.NewGuid(), baseTime.AddTicks(30))
    };

        survey.AddMeasurements(measurements);

        await new SurveyRepository(context)
            .AddAsync(survey, CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();
        var service = new SurveyReadService(readContext);

        var collected = new List<MeasurementDto>();
        string? cursor = null;

        do
        {
            var page = await service.GetMeasurementsAsync(
                survey.Id, 1, cursor, CancellationToken.None);

            Assert.NotNull(page);
            collected.AddRange(page.Items);
            cursor = page.NextCursor;

        } while (cursor is not null);

        Assert.Equal(3, collected.Count);

        var expectedTimes = measurements
            .OrderBy(m => m.MeasuredAt)
            .Select(m => m.MeasuredAt)
            .ToList();

        Assert.Equal(
            expectedTimes,
            collected.Select(m => m.MeasuredAt).ToList());

        Assert.Equal(
            measurements.OrderBy(m => m.MeasuredAt).Select(m => m.Id),
            collected.Select(m => m.Id));
    }



    [Fact]
    public async Task GetMeasurementsAsync_ReturnsNullCursorWhenLastPageIsExactlyFull()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var survey = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Exactly full last page test",
            null);

        var measurements = Enumerable.Range(0, 6)
            .Select(i => CreateMeasurement(
                Guid.NewGuid(),
                new DateTimeOffset(
                    2026, 12, 1, 12, 0, 0, TimeSpan.Zero).AddMinutes(i)))
            .ToList();

        survey.AddMeasurements(measurements);

        await new SurveyRepository(context)
            .AddAsync(survey, CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();
        var service = new SurveyReadService(readContext);

        var firstPage = await service.GetMeasurementsAsync(
            survey.Id, 3, null, CancellationToken.None);

        Assert.NotNull(firstPage);
        Assert.Equal(3, firstPage.Items.Count);
        Assert.NotNull(firstPage.NextCursor);

        var secondPage = await service.GetMeasurementsAsync(
            survey.Id, 3, firstPage.NextCursor, CancellationToken.None);

        Assert.NotNull(secondPage);
        Assert.Equal(3, secondPage.Items.Count);
        Assert.Null(secondPage.NextCursor);

        var collectedIds = firstPage.Items
            .Concat(secondPage.Items)
            .Select(m => m.Id)
            .ToList();

        var expectedIds = measurements
            .OrderBy(m => m.MeasuredAt)
            .ThenBy(m => m.Id)
            .Select(m => m.Id)
            .ToList();

        Assert.Equal(expectedIds, collectedIds);
        Assert.Equal(6, collectedIds.Distinct().Count());
    }


    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    public async Task GetMeasurementsAsync_ThrowsWhenPageSizeIsInvalid(
    int pageSize)
    {
        await using var context = _fixture.CreateContext();

        var service = new SurveyReadService(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.GetMeasurementsAsync(
                Guid.NewGuid(),
                pageSize,
                null,
                CancellationToken.None));
    }

    [Fact]
    public async Task GetMeasurementsAsync_ThrowsWhenCursorIsInvalid()
    {
        await using var context = _fixture.CreateContext();

        var service = new SurveyReadService(context);

        await Assert.ThrowsAsync<FormatException>(
            () => service.GetMeasurementsAsync(
                Guid.NewGuid(),
                10,
                "invalid-cursor",
                CancellationToken.None));
    }


    [Fact]
    public async Task GetMeasurementsAsync_ReturnsOnlyMeasurementsFromRequestedSurvey()
    {
        await using var context = _fixture.CreateContext();

        var reservoir = CreateReservoir();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        await reservoirRepository.AddAsync(
            reservoir,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var surveyWithoutMeasurements = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Survey without measurements",
            null);

        var surveyWithMeasurements = new Survey(
            reservoir.Id,
            DateTimeOffset.UtcNow,
            "Survey with measurements",
            null);

        var expectedMeasurements = new[]
        {
        CreateMeasurement(
            Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)),

        CreateMeasurement(
            Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 1, 12, 1, 0, TimeSpan.Zero))
    };

        surveyWithMeasurements.AddMeasurements(expectedMeasurements);

        var surveyRepository = new SurveyRepository(context);

        await surveyRepository.AddAsync(
            surveyWithoutMeasurements,
            CancellationToken.None);

        await surveyRepository.AddAsync(
            surveyWithMeasurements,
            CancellationToken.None);

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var service = new SurveyReadService(readContext);

        var emptyResult = await service.GetMeasurementsAsync(
            surveyWithoutMeasurements.Id,
            10,
            null,
            CancellationToken.None);

        Assert.NotNull(emptyResult);
        Assert.Empty(emptyResult.Items);
        Assert.Null(emptyResult.NextCursor);

        var populatedResult = await service.GetMeasurementsAsync(
            surveyWithMeasurements.Id,
            10,
            null,
            CancellationToken.None);

        Assert.NotNull(populatedResult);
        Assert.Equal(2, populatedResult.Items.Count);
        Assert.Null(populatedResult.NextCursor);

        Assert.Equal(
            expectedMeasurements.Select(m => m.Id).OrderBy(id => id),
            populatedResult.Items.Select(m => m.Id).OrderBy(id => id));
    }


    private static Reservoir CreateReservoir()
    {
        return new Reservoir(
            $"Read Service Test {Guid.NewGuid():N}",
            new List<Coordinate>
            {
                new(10, 20),
                new(11, 21),
                new(12, 20),
                new(13, 22)
            },
            null);
    }

    private static Measurement CreateMeasurement(
        Guid id,
        DateTimeOffset measuredAt)
    {
        return new Measurement(
            id,
            new Coordinate(10, 20),
            new Depth(5),
            null,
            null,
            measuredAt);
    }
}
