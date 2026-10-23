using AcuideMonitor.Domain.Enums;
using AcuideMonitor.Domain.Exceptions;

namespace AcuideMonitor.Domain.Entities;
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

        if (Status != SurveyStatus.InProgress)
            throw new DomainException(
                "Só é possível adicionar medições a um levantamento em andamento.");

        _measurements.Add(measurement);
    }

    public void AddMeasurements(IEnumerable<Measurement> measurements)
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

        // Só altera a coleção depois de validar o lote inteiro.
        _measurements.AddRange(batch);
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

        CompletedAt = completedAt;
        Status = SurveyStatus.Completed;
    }
}