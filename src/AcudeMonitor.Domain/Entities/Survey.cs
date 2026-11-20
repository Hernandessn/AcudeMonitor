using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.Exceptions;

namespace AcudeMonitor.Domain.Entities;

public class Survey
{
    private readonly List<Measurement> _measurements = [];

    private Survey()
    {
        Equipment = null;
        Observations = null;
    }

    public Guid Id { get; private set; }
    public Guid ReservoirId { get; private set; }
    public SurveyStatus Status { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? Equipment { get; private set; }
    public string? Observations { get; private set; }

    public IReadOnlyCollection<Measurement> Measurements =>
        _measurements.AsReadOnly();

    public Survey(
        Guid reservoirId,
        DateTimeOffset startedAt,
        string? equipment = null,
        string? observations = null)
    {
        if (reservoirId == Guid.Empty)
            throw new DomainException(
                "O reservatório é obrigatório.");

        if (startedAt == default)
            throw new DomainException(
                "A data e hora de início do levantamento são obrigatórias.");

        Id = Guid.NewGuid();
        ReservoirId = reservoirId;
        StartedAt = startedAt;
        Equipment = equipment;
        Observations = observations;
        Status = SurveyStatus.InProgress;
    }


    public void AddMeasurement(Measurement measurement)
    {
        ArgumentNullException.ThrowIfNull(measurement);

        AddMeasurements([measurement]);
    }

    public AddMeasurementsResult AddMeasurements(
        IEnumerable<Measurement> measurements)
    {
        ArgumentNullException.ThrowIfNull(measurements);

        if (Status != SurveyStatus.InProgress)
            throw new DomainException(
                "Só é possível adicionar medições a um levantamento em andamento.");

        var batch = measurements.ToList();

        if (batch.Count == 0)
            throw new DomainException(
                "O lote deve conter pelo menos uma medição.");

        if (batch.Any(measurement => measurement is null))
            throw new DomainException(
                "O lote não pode conter medições nulas.");

        var existingIds = _measurements
            .Select(measurement => measurement.Id)
            .ToHashSet();

        var accepted = new List<Guid>();
        var alreadyExisted = new List<Guid>();

        foreach (var measurement in batch)
        {
            if (!existingIds.Add(measurement.Id))
            {
                alreadyExisted.Add(measurement.Id);
                continue;
            }

            accepted.Add(measurement.Id);
            _measurements.Add(measurement);
        }

        return new AddMeasurementsResult(
            accepted.AsReadOnly(),
            alreadyExisted.AsReadOnly());
    }
    public void Complete(DateTimeOffset completedAt)
    {
        if (Status != SurveyStatus.InProgress)
            throw new DomainException(
                "Somente um levantamento em andamento pode ser concluído.");

        if (_measurements.Count == 0)
            throw new DomainException(
                "Não é possível concluir um levantamento sem medições.");

        if (completedAt == default)
            throw new DomainException(
                "A data e hora de conclusão são obrigatórias.");

        if (completedAt < StartedAt)
            throw new DomainException(
                "A conclusão não pode ocorrer antes do início do levantamento.");

        var lastMeasurementAt = _measurements.Max(
            measurement => measurement.MeasuredAt);

        if (completedAt < lastMeasurementAt)
            throw new DomainException(
                "A conclusão não pode ocorrer antes da última medição.");


        CompletedAt = completedAt;
        Status = SurveyStatus.Completed;
    }
}