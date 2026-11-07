using AcudeMonitor.Application.Exceptions;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class MeasurementConstraintTests
{
    private readonly MySqlFixture _fixture;
    private const int MySqlErrorRowIsReferenced = 1451;

    public MeasurementConstraintTests(MySqlFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task AddMeasurements_ToAlreadySavedSurvey_InsertsWithoutUpdate()
    {
        Guid surveyId;
        Guid firstMeasurementId;
        Guid secondMeasurementId;

        // CONTEXTO A: Criar e persistir
        await using (var contextA = _fixture.CreateContext())
        {
            var reservoirRepository = new ReservoirRepository(contextA);
            var surveyRepository = new SurveyRepository(contextA);
            var unitOfWork = new UnitOfWork(contextA);
            var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
            {
                new Coordinate(10, 20),
                new Coordinate(11, 21),
                new Coordinate(12, 20),
                new Coordinate(13, 22)
            }, null);

            await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.Zero);

            var firstMeasurement = new Measurement(
                Guid.NewGuid(),
                new Coordinate(10, 20),
                new Depth(5),
                25.0,
                10.0,
                startedAt.AddMinutes(5)
            );

            var survey = new Survey(
            reservoir.Id,
            startedAt,
            "Digital depth sensor",
            "Water sampling performed near the reservoir edge.");

            survey.AddMeasurement(firstMeasurement);

            await surveyRepository.AddAsync(
                survey, CancellationToken.None);

            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            surveyId = survey.Id;
            firstMeasurementId = firstMeasurement.Id;
        }

        // CONTEXTO B: Carregar e adicionar outra medição
        await using (var contextB = _fixture.CreateContext())
        {
            var surveyRepository = new SurveyRepository(contextB);
            var unitOfWork = new UnitOfWork(contextB);
            var survey = await surveyRepository.GetByIdAsync(
            surveyId, CancellationToken.None);

            Assert.NotNull(survey);
            var secondMeasurement = new Measurement(
           Guid.NewGuid(),
           new Coordinate(11, 21),
           new Depth(10),
           null,
           null,
           new DateTimeOffset(
               2026, 11, 6, 12, 40, 0, TimeSpan.Zero)
       );

            secondMeasurement.MarkAsSuspect();

            secondMeasurementId = secondMeasurement.Id;

            survey.AddMeasurement(secondMeasurement);

            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
        // CONTEXTO C: Verificar o resultado
        await using (var contextC = _fixture.CreateContext())
        {
            var surveyRepository = new SurveyRepository(contextC);

            var result = await surveyRepository.GetByIdAsync(
                surveyId, CancellationToken.None);

            Assert.NotNull(result);

            var measurementIds = result.Measurements
            .Select(m => m.Id)
            .ToList();

            Assert.Equal(2, measurementIds.Count);
            Assert.Contains(firstMeasurementId, measurementIds);
            Assert.Contains(secondMeasurementId, measurementIds);
            Assert.Equal(SurveyStatus.InProgress, result.Status);

            var second = result.Measurements
                .Single(m => m.Id == secondMeasurementId);

            Assert.True(second.IsSuspect);
            Assert.Null(second.TemperatureC);
            Assert.Null(second.TurbidityNtu);
        }
    }
    [Fact]
    public async Task AddMeasurements_SameBatchTwice_DoesNotDuplicate()
    {
        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
            {
                new Coordinate(10, 20),
                new Coordinate(11, 21),
                new Coordinate(12, 20),
                new Coordinate(13, 22)
            }, null);

        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );

        var survey = new Survey(
        reservoir.Id,
        startedAt,
        "Digital depth sensor",
        "Water sampling performed near the reservoir edge.");

        var measurements = new List<Measurement>
        {
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(10, 20),
                new Depth(5),
                25.0,
                10.0,
                startedAt.AddMinutes(5)
            ),
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(11, 21),
                new Depth(10),
                null,
                null,
                startedAt.AddMinutes(10)
            ),
            new Measurement(
                Guid.NewGuid(),
                new Coordinate(12, 20),
                new Depth(15),
                22.0,
                8.0,
                startedAt.AddMinutes(15)
            )
        };

        await using (var contextA = _fixture.CreateContext())
        {
            var reservoirRepository = new ReservoirRepository(contextA);
            var surveyRepository = new SurveyRepository(contextA);
            var unitOfWork = new UnitOfWork(contextA);

            survey.AddMeasurements(measurements);
            await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
            await surveyRepository.AddAsync(survey, CancellationToken.None);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

        }
        await using (var contextB = _fixture.CreateContext())
        {
            var surveyRepository = new SurveyRepository(contextB);
            var unitOfWork = new UnitOfWork(contextB);

            var existingSurvey = await surveyRepository.GetByIdAsync(
                survey.Id,
                CancellationToken.None
            );

            Assert.NotNull(existingSurvey);

            var addResult = existingSurvey.AddMeasurements(measurements);

            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            Assert.Empty(addResult.Accepted);
            Assert.Equal(3, addResult.AlreadyExisted.Count);
        }
        await using (var contextC = _fixture.CreateContext())
        {
            var surveyRepository = new SurveyRepository(contextC);

            var result = await surveyRepository.GetByIdAsync(
                survey.Id,
                CancellationToken.None
            );

            Assert.NotNull(result);
            Assert.Equal(3, result.Measurements.Count);

            var persistedIds = result.Measurements
                .Select(m => m.Id)
                .ToHashSet();

            foreach (var measurement in measurements)
            {
                Assert.Contains(measurement.Id, persistedIds);
            }
        }
    }
    [Fact]
    public async Task SameMeasurementId_InTwoSurveys_IsAccepted()
    {
        await using var context = _fixture.CreateContext();
        var reservoirRepository = new ReservoirRepository(context);
        var surveyRepository = new SurveyRepository(context);
        var unitOfWork = new UnitOfWork(context);

        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
        }, null);

        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );

        var survey1 = new Survey(
        reservoir.Id,
        startedAt,
        "Digital depth sensor",
        "Water sampling performed near the reservoir edge.");
        var survey2 = new Survey(
            reservoir.Id,
            startedAt.AddHours(1),
            "Digital depth sensor",
            "Water sampling performed near the reservoir edge."
        );

        var measurementId = Guid.Parse("434a6257-d3fa-42b8-b2ff-b4bc17050999");
        var measurement1 = new Measurement(
            measurementId,
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            startedAt.AddMinutes(5)
        );

        survey1.AddMeasurement(measurement1);

        var measurement2 = new Measurement(
            measurementId,
            new Coordinate(11, 21),
            new Depth(10),
            null,
            null,
            startedAt.AddMinutes(10)
        );

        survey2.AddMeasurement(measurement2);

        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await surveyRepository.AddAsync(survey1, CancellationToken.None);
        await surveyRepository.AddAsync(survey2, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        await using var readContext = _fixture.CreateContext();
        var readSurveyRepository = new SurveyRepository(readContext);

        var result1 = await readSurveyRepository.GetByIdAsync(
            survey1.Id,
            CancellationToken.None
        );

        var result2 = await readSurveyRepository.GetByIdAsync(
            survey2.Id,
            CancellationToken.None
        );

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.Single(result1.Measurements);
        Assert.Single(result2.Measurements);
        Assert.Equal(measurementId, result1.Measurements.Single().Id);
        Assert.Equal(measurementId, result2.Measurements.Single().Id);

        Assert.NotEqual(result1.Id, result2.Id);

    }
    [Fact]
    public async Task DuplicateMeasurementId_InSameSurvey_ThrowsDuplicateKeyException()
    {
        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
            {
                new Coordinate(10, 20),
                new Coordinate(11, 21),
                new Coordinate(12, 20),
                new Coordinate(13, 22)
            }, null);
        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );
        var survey = new Survey(
            reservoir.Id,
            startedAt,
            "Digital depth sensor",
            "Water sampling performed near the reservoir edge."
        );
        var surveyId = survey.Id;
        var measurementId = Guid.Parse("434a6257-d3fa-42b8-b2ff-b4bc17050999");

        await using (var contextA = _fixture.CreateContext())
        {
            var reservoirRepository = new ReservoirRepository(contextA);
            var surveyRepository = new SurveyRepository(contextA);
            var unitOfWork = new UnitOfWork(contextA);

            var measurement = new Measurement(
                measurementId,
                new Coordinate(10, 20),
                new Depth(5),
                25.0,
                10.0,
                startedAt.AddMinutes(5)
            );

            survey.AddMeasurement(measurement);
            await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
            await surveyRepository.AddAsync(survey, CancellationToken.None);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

        }
        await using (var contextB = _fixture.CreateContext())
        {
            var unitOfWork = new UnitOfWork(contextB);

            var duplicateMeasurement = new Measurement(
                measurementId,
                new Coordinate(11, 21),
                new Depth(10),
                null,
                null,
                startedAt.AddMinutes(10)
            );

            contextB.Entry(duplicateMeasurement)
                .Property<Guid>("SurveyId")
                .CurrentValue = surveyId;

            contextB.Add(duplicateMeasurement);

            await Assert.ThrowsAsync<DuplicateKeyException>(async () =>
            {
                await unitOfWork.SaveChangesAsync(CancellationToken.None);
            });

            Assert.Empty(contextB.ChangeTracker.Entries());
        }
    }
    [Fact]
    public async Task DeleteReservoir_WithSurveys_IsRejected()
    {
        // Arrange: criar os dados
        var reservoir = new Reservoir(
            "Reservoir Test",
            new List<Coordinate>
            {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
            },
            null
        );

        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );

        var survey = new Survey(
           reservoir.Id,
           startedAt,
           "Digital depth sensor",
           "Water sampling performed near the reservoir edge."
        );

        var reservoirId = reservoir.Id;
        var surveyId = survey.Id;

        // Act 1: persistir Reservoir e Survey
        await using (var contextA = _fixture.CreateContext())
        {
            var reservoirRepository = new ReservoirRepository(contextA);
            var surveyRepository = new SurveyRepository(contextA);
            var unitOfWork = new UnitOfWork(contextA);

            await reservoirRepository.AddAsync(
                reservoir,
                CancellationToken.None
            );

            await surveyRepository.AddAsync(
                survey,
                CancellationToken.None
            );

            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        // Act 2: tentar excluir o Reservoir
        await using (var contextB = _fixture.CreateContext())
        {
            var unitOfWork = new UnitOfWork(contextB);

            var existingReservoir = await contextB.Set<Reservoir>()
                .FindAsync(reservoirId);

            Assert.NotNull(existingReservoir);

            contextB.Remove(existingReservoir);

            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => unitOfWork.SaveChangesAsync(CancellationToken.None)
            );

            var mysqlException = Assert.IsType<MySqlException>(
                exception.InnerException
            );

            Assert.Equal(MySqlErrorRowIsReferenced, mysqlException.Number);
        }

        // Assert: verificar se os registros continuam existindo
        await using (var contextC = _fixture.CreateContext())
        {
            var existingReservoir = await contextC.Set<Reservoir>()
                .FindAsync(reservoirId);

            var surveyRepository = new SurveyRepository(contextC);

            var existingSurvey = await surveyRepository.GetByIdAsync(
                surveyId,
                CancellationToken.None
            );

            Assert.NotNull(existingReservoir);
            Assert.NotNull(existingSurvey);

            Assert.Equal(reservoirId, existingSurvey.ReservoirId);
        }
    }
    [Fact]
    public async Task DeleteSurvey_CascadesToMeasurements()
    {
        // Arrange: criar as entidades
        var reservoir = new Reservoir(
            "Reservoir Test",
            new List<Coordinate>
            {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
            },
            null
        );

        var startedAt = new DateTimeOffset(
            2026, 11, 6, 12, 30, 0, TimeSpan.FromHours(-3)
        );

        var survey = new Survey(
           reservoir.Id,
           startedAt,
           "Digital depth sensor",
           "Water sampling performed near the reservoir edge."
        );

        var measurements = new List<Measurement>
    {
        new Measurement(
            Guid.NewGuid(),
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            startedAt.AddMinutes(5)
        ),

        new Measurement(
            Guid.NewGuid(),
            new Coordinate(11, 21),
            new Depth(10),
            26.0,
            12.0,
            startedAt.AddMinutes(10)
        ),

        new Measurement(
            Guid.NewGuid(),
            new Coordinate(12, 22),
            new Depth(15),
            null,
            null,
            startedAt.AddMinutes(15)
        )
    };

        foreach (var measurement in measurements)
        {
            survey.AddMeasurement(measurement);
        }

        var surveyId = survey.Id;
        var measurementIds = measurements.Select(m => m.Id).ToList();

        // Act 1: persistir Reservoir, Survey e Measurements
        await using (var contextA = _fixture.CreateContext())
        {
            var reservoirRepository = new ReservoirRepository(contextA);
            var surveyRepository = new SurveyRepository(contextA);
            var unitOfWork = new UnitOfWork(contextA);

            await reservoirRepository.AddAsync(
                reservoir,
                CancellationToken.None
            );

            await surveyRepository.AddAsync(
                survey,
                CancellationToken.None
            );

            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        // Act 2: excluir a Survey diretamente no banco
        await using (var contextB = _fixture.CreateContext())
        {
            await contextB.Set<Survey>()
                .Where(s => s.Id == surveyId)
                .ExecuteDeleteAsync();
        }

        // Assert: verificar se a Survey e as Measurements foram excluídas
        await using (var contextC = _fixture.CreateContext())
        {
            var deletedSurvey = await contextC.Set<Survey>()
                .FindAsync(surveyId);

            var remainingMeasurements = await contextC.Set<Measurement>()
                .Where(m => measurementIds.Contains(m.Id))
                .ToListAsync();

            Assert.Null(deletedSurvey);
            Assert.Empty(remainingMeasurements);
        }
    }
}
