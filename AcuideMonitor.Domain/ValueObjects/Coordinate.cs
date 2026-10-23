using AcuideMonitor.Domain.Exceptions;

namespace AcuideMonitor.Domain.ValueObjects;

public sealed record Coordinate
{
    public double Latitude { get; }
    public double Longitude { get; }
    public Coordinate(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new DomainException(
                "A latitude deve ser um valor finito entre -90 e 90.");

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new DomainException(
                "A longitude deve ser um valor finito entre -180 e 180.");

        Latitude = latitude;
        Longitude = longitude;
    }

}
