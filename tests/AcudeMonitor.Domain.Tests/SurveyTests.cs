using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.Exceptions;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Domain.Tests;

public class SurveyTests
{
    private static Measurement CreateValidMeasurement(
        DateTimeOffset? measuredAt = null)
    {
        var position = new Coordinate(10, 20);
        var depth = new Depth(100);

        return new Measurement(
            Guid.NewGuid(),
            position,
            depth,
            null,
            null,
            measuredAt ?? DateTimeOffset.UtcNow
        );
    }
    private static Survey CreateSurveyInProgress()
    {
        return new Survey(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Equipamento",
            "Observações"
);
    }
    [Fact]
    public void CompleteWithoutMeasurements_ShouldThrowDomainException()
    {
        var survey = CreateSurveyInProgress();

        Assert.Throws<DomainException>(
            () => survey.Complete(survey.StartedAt.AddDays(2))
        );
    }

    [Fact]
    public void AddMeasurementToCompletedSurvey_ShouldThrowDomainException()
    {
        var measurement = CreateValidMeasurement();

        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };

        var reservoir = new Reservoir("Exemplo", outline, "Notas de exemplo");
        var startedAt = DateTimeOffset.Now;
        var survey = new Survey(reservoir.Id, startedAt, "Equipamento", "Observações");

        survey.AddMeasurement(measurement);
        survey.Complete(startedAt.AddDays(2));

        Assert.Throws<DomainException>(() => survey.AddMeasurement(measurement));

    }
    [Fact]
    public void CompleteBeforeStart_ShouldThrowDomainException()
    {
        var outline = new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20)
        };
        var startedAt = DateTimeOffset.Now;

        var measurement = CreateValidMeasurement();
        var reservoir = new Reservoir("Exemplo", outline, "Notas de exemplo");
        var survey = new Survey(reservoir.Id, startedAt, "Equipamento", "Observações");

        survey.AddMeasurement(measurement);
        Assert.Throws<DomainException>(() => survey.Complete(startedAt.AddDays(-3)));
    }

    [Fact]
    public void AddMeasurements_ValidBatch_AddsAll()
    {
        var survey = CreateSurveyInProgress();

        var measurements = new List<Measurement>
        {
            CreateValidMeasurement(),
            CreateValidMeasurement(),
            CreateValidMeasurement()
        };

        survey.AddMeasurements(measurements);

        Assert.Equal(3, survey.Measurements.Count);
    }
    [Fact]
    public void AddMeasurements_EmptyBatch_ThrowsDomainException()
    {
        var survey = CreateSurveyInProgress();

        var measurements = new List<Measurement>();

        Assert.Throws<DomainException>(() => survey.AddMeasurements(measurements));
    }

    [Fact]
    public void AddMeasurements_NullBatch_ThrowsArgumentNullException()
    {
        var survey = CreateSurveyInProgress();

        Assert.Throws<ArgumentNullException>(
            () => survey.AddMeasurements(null!)
        );
    }

    [Fact]
    public void AddMeasurements_BatchWithNull_ThrowsAndAddsNothing()
    {
        var survey = CreateSurveyInProgress();

        var measurements = new List<Measurement>
        {
            CreateValidMeasurement(),
            null!,
            CreateValidMeasurement()
        };

        Assert.Throws<DomainException>(() => survey.AddMeasurements(measurements));
        Assert.Empty(survey.Measurements);
    }

    [Fact]
    public void AddMeasurements_WhenCompleted_ThrowsDomainException()
    {
        var survey = CreateSurveyInProgress();

        var measurements = new List<Measurement>
        {
            CreateValidMeasurement(),
            CreateValidMeasurement(),
            CreateValidMeasurement()
        };

        survey.AddMeasurements(measurements);
        survey.Complete(survey.StartedAt.AddDays(3));

        Assert.Throws<DomainException>(() => survey.AddMeasurements(measurements));
    }

    [Fact]
    public void AddMeasurements_SameBatchTwice_DoesNotDuplicate()
    {
        var survey = CreateSurveyInProgress();

        var measurements = new List<Measurement>
    {
        CreateValidMeasurement(),
        CreateValidMeasurement(),
        CreateValidMeasurement()
    };

        var firstResult = survey.AddMeasurements(measurements);
        var secondResult = survey.AddMeasurements(measurements);

        Assert.Equal(3, survey.Measurements.Count);

        Assert.Equal(
            measurements.Select(m => m.Id),
            firstResult.Accepted);

        Assert.Empty(firstResult.AlreadyExisted);

        Assert.Empty(secondResult.Accepted);

        Assert.Equal(
            measurements.Select(m => m.Id),
            secondResult.AlreadyExisted);
    }

    [Fact]
    public void Constructor_ValidData_StartsInProgress()
    {
        var survey = new Survey(
            Guid.NewGuid(),
            DateTimeOffset.Now,
            "Equipamento",
            "Observações"
        );

        Assert.Equal(SurveyStatus.InProgress, survey.Status);

        Assert.NotEqual(Guid.Empty, survey.Id);
    }

    [Fact]
    public void Constructor_EmptyReservoirId_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Survey(
            Guid.Empty,
            DateTimeOffset.Now,
            "Equipamento",
            "Observações"
        ));
    }
    [Fact]
    public void Complete_ValidSurvey_SetsStatusAndCompletedAt()
    {
        var survey = CreateSurveyInProgress();
        var measurement = CreateValidMeasurement();
        var completedAt = DateTimeOffset.UtcNow.AddDays(2);

        survey.AddMeasurement(measurement);
        survey.Complete(completedAt);

        Assert.Equal(SurveyStatus.Completed, survey.Status);
        Assert.Equal(completedAt, survey.CompletedAt);
    }
    [Fact]
    public void Complete_Twice_ThrowsDomainException()
    {
        var survey = CreateSurveyInProgress();
        var measurement = CreateValidMeasurement();
        var completedAt = DateTimeOffset.UtcNow.AddDays(2);

        survey.AddMeasurement(measurement);
        survey.Complete(completedAt);
        
        Assert.Throws<DomainException>(()=> survey.Complete(completedAt));
    }
    [Fact]
    public void AddMeasurement_Valid_AppendsToMeasurements()
    {
        var survey = CreateSurveyInProgress();
        var measurement = CreateValidMeasurement();

        survey.AddMeasurement(measurement);

        Assert.Contains(measurement, survey.Measurements);
        Assert.Single(survey.Measurements);
    }
    [Fact]
    public void AddMeasurement_Null_ThrowsArgumentNullException()
    {
        var survey = CreateSurveyInProgress();

        Assert.Throws<ArgumentNullException>(
            () => survey.AddMeasurement(null!)
        );
    }
    [Fact]
    public void Constructor_DefaultStartedAt_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Survey(
            Guid.NewGuid(),
            default(DateTimeOffset),
            "Equipamento",
            "Observações"
        ));
    }
    [Fact]
    public void Complete_BeforeStart_ShouldThrowDomainException()
    {
        // Arrange
        var survey = CreateSurveyInProgress();
        survey.AddMeasurement(CreateValidMeasurement());

        var completedAt = survey.StartedAt.AddDays(-3);

        // Act
        var ex = Assert.Throws<DomainException>(
            () => survey.Complete(completedAt));

        // Assert
        Assert.Contains(
            "A conclusão não pode ocorrer antes do início do levantamento.",
            ex.Message);
    }
    [Fact]
    public void Complete_WithDefaultDate_ThrowsDomainException()
    {
        // Arrange
        var survey = CreateSurveyInProgress();
        survey.AddMeasurement(CreateValidMeasurement());

        // Act
        var ex = Assert.Throws<DomainException>(
            () => survey.Complete(default));

        // Assert
        Assert.Contains(
            "A data e hora de conclusão são obrigatórias.",
            ex.Message);
    }
    [Fact]
    public void Complete_AtExactStartTime_Succeeds()
    {
        var startedAt = new DateTimeOffset(
            2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

        var survey = new Survey(Guid.NewGuid(), startedAt);

        survey.AddMeasurement(
            CreateValidMeasurement(startedAt));

        survey.Complete(startedAt);

        Assert.Equal(SurveyStatus.Completed, survey.Status);
        Assert.Equal(startedAt, survey.CompletedAt!.Value);
    }
    [Fact]
    public void Measurements_ShouldBeReadOnly()
    {
        // Arrange
        var survey = CreateSurveyInProgress();
        survey.AddMeasurement(CreateValidMeasurement());

        var measurements =
            Assert.IsAssignableFrom<ICollection<Measurement>>(
                survey.Measurements);

        var initialCount = survey.Measurements.Count;

        // Act + Assert
        Assert.True(measurements.IsReadOnly);

        Assert.Throws<NotSupportedException>(
            () => measurements.Add(CreateValidMeasurement()));

        Assert.Equal(initialCount, survey.Measurements.Count);
    }
    [Fact]
    public void AddMeasurements_WhenCompleted_KeepsExistingMeasurements()
    {
        // Arrange
        var survey = CreateSurveyInProgress();
        survey.AddMeasurement(CreateValidMeasurement());

        survey.Complete(survey.StartedAt.AddMinutes(1));

        var initialCount = survey.Measurements.Count;
        var newMeasurements = new List<Measurement>
    {
        CreateValidMeasurement(),
        CreateValidMeasurement()
    };

        // Act
        Assert.Throws<DomainException>(
            () => survey.AddMeasurements(newMeasurements));

        // Assert
        Assert.Equal(initialCount, survey.Measurements.Count);
    }

    [Fact]
    public void AddMeasurements_MixedBatch_AcceptsOnlyNew()
    {
        var survey = CreateSurveyInProgress();

        var existing = CreateValidMeasurement();
        var newMeasurement = CreateValidMeasurement();

        survey.AddMeasurement(existing);

        var result = survey.AddMeasurements(
            [existing, newMeasurement]);

        Assert.Equal(2, survey.Measurements.Count);
        Assert.Equal([newMeasurement.Id], result.Accepted);
        Assert.Equal([existing.Id], result.AlreadyExisted);
    }

    [Fact]
    public void AddMeasurements_DuplicateIdsInsideBatch_AcceptsOnlyFirst()
    {
        var survey = CreateSurveyInProgress();

        var measurement = CreateValidMeasurement();

        var result = survey.AddMeasurements(
            [measurement, measurement]);

        Assert.Single(survey.Measurements);
        Assert.Equal([measurement.Id], result.Accepted);
        Assert.Equal([measurement.Id], result.AlreadyExisted);
    }

    [Fact]
    public void AddMeasurements_SameIdDifferentContent_KeepsOriginal()
    {
        var survey = CreateSurveyInProgress();

        var id = Guid.NewGuid();
        var measuredAt = DateTimeOffset.UtcNow;

        var original = new Measurement(
            id,
            new Coordinate(10, 20),
            new Depth(100),
            25.0,
            5.0,
            measuredAt);

        var differentContent = new Measurement(
            id,
            new Coordinate(11, 21),
            new Depth(200),
            30.0,
            10.0,
            measuredAt.AddMinutes(1));

        survey.AddMeasurements([original]);

        var result = survey.AddMeasurements([differentContent]);

        var stored = Assert.Single(survey.Measurements);

        Assert.Equal(id, stored.Id);
        Assert.Equal(original.Position, stored.Position);
        Assert.Equal(original.Depth, stored.Depth);
        Assert.Equal(original.TemperatureC, stored.TemperatureC);
        Assert.Equal(original.TurbidityNtu, stored.TurbidityNtu);
        Assert.Equal(original.MeasuredAt, stored.MeasuredAt);

        Assert.Empty(result.Accepted);
        Assert.Equal([id], result.AlreadyExisted);
    }

    [Fact]
    public void Complete_BeforeLastMeasurement_ThrowsDomainException()
    {
        var startedAt = new DateTimeOffset(
            2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

        var measurementAt = startedAt.AddMinutes(10);
        var completedAt = startedAt.AddMinutes(9);

        var survey = new Survey(Guid.NewGuid(), startedAt);

        survey.AddMeasurement(
            CreateValidMeasurement(measurementAt));

        var exception = Assert.Throws<DomainException>(
            () => survey.Complete(completedAt));

        Assert.Contains(
            "A conclusão não pode ocorrer antes da última medição.",
            exception.Message);

        Assert.Equal(SurveyStatus.InProgress, survey.Status);
        Assert.Null(survey.CompletedAt);
    }
}
