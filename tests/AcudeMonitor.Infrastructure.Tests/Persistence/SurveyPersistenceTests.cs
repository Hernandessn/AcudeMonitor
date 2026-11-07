using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Tests.Fixtures;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class SurveyPersistenceTests
{
    private readonly MySqlFixture _fixture;

    public SurveyPersistenceTests(MySqlFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task Survey_InProgress_RoundTrip_CompletedAtIsNull()
    {
        await using var context = _fixture.CreateContext();
        var reservoirRepository = new ReservoirRepository(context);

        var unitOfWork = new UnitOfWork(context);

        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
        }, null);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);


        var surveyRepository = new SurveyRepository(context);

        var startedAt = new DateTime(
            2026, 11, 6, 12, 30, 0, DateTimeKind.Utc
        );
        var survey = new Survey(
        reservoir.Id,
        startedAt,
        "Digital depth sensor",
        "Water sampling performed near the reservoir edge.");

        await surveyRepository.AddAsync(survey, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var readSurveyRepository = new SurveyRepository(readContext);

        var result = await readSurveyRepository.GetByIdAsync(
            survey.Id,
            CancellationToken.None
        );

        Assert.NotNull(result);
        Assert.Equal(survey.ReservoirId, result.ReservoirId);
        Assert.Equal(survey.StartedAt, result.StartedAt);
        Assert.Null(result.CompletedAt);
        Assert.Equal(SurveyStatus.InProgress, result.Status);
        Assert.Equal(survey.Equipment, result.Equipment);
        Assert.Equal(survey.Observations, result.Observations);
    }

    [Fact]
    public async Task Survey_WithMeasurements_RoundTrip_PreservesAllFields()
    {
        await using var context = _fixture.CreateContext();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
        }, null);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var measuredAt1 = new DateTimeOffset(
            2026, 11, 6, 12, 35, 0, TimeSpan.FromHours(-3)
        );

        var measuredAt2 = new DateTimeOffset(
            2026, 11, 6, 12, 40, 0, TimeSpan.FromHours(-3)
        );

        var firstMeasurement = new Measurement(
            Guid.NewGuid(),
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            measuredAt1
        );

        var secondMeasurement = new Measurement(
            Guid.NewGuid(),
            new Coordinate(11, 21),
            new Depth(10),
            null,
            null,
            measuredAt2
        );

        secondMeasurement.MarkAsSuspect();

        var measurements = new List<Measurement>
        {
            firstMeasurement,
            secondMeasurement
        };
        var startedAt = new DateTime(
            2026, 11, 6, 12, 30, 0, DateTimeKind.Utc
        );

        var surveyRepository = new SurveyRepository(context);
        var survey = new Survey(
        reservoir.Id,
        startedAt,
        "Digital depth sensor",
        "Water sampling performed near the reservoir edge.");

        survey.AddMeasurements(measurements);
        await surveyRepository.AddAsync(survey, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var readSurveyRepository = new SurveyRepository(readContext);

        var result = await readSurveyRepository.GetByIdAsync(
            survey.Id,
            CancellationToken.None
        );

        Assert.NotNull(result);
        Assert.Equal(survey.ReservoirId, result.ReservoirId);
        Assert.Equal(survey.StartedAt, result.StartedAt);
        Assert.Null(result.CompletedAt);
        Assert.Equal(SurveyStatus.InProgress, result.Status);
        Assert.Equal(survey.Equipment, result.Equipment);
        Assert.Equal(survey.Observations, result.Observations);
        Assert.Equal(measurements.Count, result.Measurements.Count);

        foreach (var expected in measurements)
        {
            var actual = result.Measurements
                .Single(m => m.Id == expected.Id);

            Assert.Equal(expected.Id, actual.Id);

            Assert.Equal(expected.Position.Latitude, actual.Position.Latitude);
            Assert.Equal(expected.Position.Longitude, actual.Position.Longitude);

            Assert.Equal(expected.Depth.Meters, actual.Depth.Meters);

            Assert.Equal(expected.TemperatureC, actual.TemperatureC);
            Assert.Equal(expected.TurbidityNtu, actual.TurbidityNtu);

            Assert.Equal(expected.MeasuredAt, actual.MeasuredAt);
            Assert.Equal(expected.IsSuspect, actual.IsSuspect);
        }
    }
    [Fact]
    public async Task Survey_Completed_RoundTrip_PreservesCompletedAt()
    {
        await using var context = _fixture.CreateContext();
        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
        }, null);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);


        var surveyRepository = new SurveyRepository(context);

        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );

        var completedAt = new DateTimeOffset(
            2026, 11, 6, 13, 30, 0, TimeSpan.FromHours(-3)
        );
        var survey = new Survey(
        reservoir.Id,
        startedAt,
        "Digital depth sensor",
        "Water sampling performed near the reservoir edge.");

        var measurement = new Measurement(
            Guid.NewGuid(),
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            startedAt.AddMinutes(10)
        );

        survey.AddMeasurement(measurement);
        survey.Complete(completedAt);

        await surveyRepository.AddAsync(survey, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();

        var readSurveyRepository = new SurveyRepository(readContext);

        var result = await readSurveyRepository.GetByIdAsync(
            survey.Id,
            CancellationToken.None
        );
        Assert.NotNull(result);
        Assert.Equal(survey.ReservoirId, result.ReservoirId);
        Assert.Equal(survey.StartedAt, result.StartedAt);
        Assert.NotNull(result.CompletedAt);
        Assert.Equal(SurveyStatus.Completed, result.Status);
        Assert.Equal(
            completedAt.UtcDateTime,
            result.CompletedAt.Value.UtcDateTime
        );
    }
}
