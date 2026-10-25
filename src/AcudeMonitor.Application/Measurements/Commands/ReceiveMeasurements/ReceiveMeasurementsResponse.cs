namespace AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;

public record ReceiveMeasurementsResponse(
    IReadOnlyList<Guid> Accepted,
    IReadOnlyList<Guid> AlreadyExisted
);
