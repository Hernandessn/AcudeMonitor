using AcuideMonitor.Domain.Exceptions;

namespace AcuideMonitor.Domain.ValueObjects;

public sealed record Depth
{
    public double Meters { get; }
    public Depth(double meters)
    {
        if (double.IsNaN(meters) || double.IsInfinity(meters) || meters < 0)
        {
            throw new DomainException(
                "A profundidade deve ser um valor finito e não negativo.");
        }
        Meters = meters;
    }
}
