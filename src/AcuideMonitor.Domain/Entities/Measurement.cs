using AcuideMonitor.Domain.Exceptions;
using AcuideMonitor.Domain.ValueObjects;

namespace AcuideMonitor.Domain.Entities;

public class Measurement
{
    public Guid Id { get; private set; }
    public Coordinate Position { get; private set; }
    public Depth Depth { get; private set; }
    public double? TemperatureC { get; private set; }
    public double? TurbidityNtu { get; private set; }
    public DateTimeOffset MeasuredAt { get; private set; }
    public bool IsSuspect { get; private set; }

    public Measurement(
      Coordinate position,
      Depth depth,
      double? temperatureC,
      double? turbidityNtu,
      DateTimeOffset measuredAt)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(depth);

        if (temperatureC.HasValue &&
            !double.IsFinite(temperatureC.Value))
        {
            throw new DomainException(
                "A temperatura deve ser um valor finito.");
        }

        if (turbidityNtu.HasValue &&
            (!double.IsFinite(turbidityNtu.Value) ||
             turbidityNtu.Value < 0))
        {
            throw new DomainException(
                "A turbidez deve ser um valor finito e não negativo.");
        }

        if (measuredAt == default)
            throw new DomainException(
                "A data e hora da medição são obrigatórias.");

        Id = Guid.NewGuid();
        Position = position;
        Depth = depth;
        TemperatureC = temperatureC;
        TurbidityNtu = turbidityNtu;
        MeasuredAt = measuredAt;
        IsSuspect = false;
    }

    public void MarkAsSuspect()
    {
        IsSuspect = true;
    }
}
