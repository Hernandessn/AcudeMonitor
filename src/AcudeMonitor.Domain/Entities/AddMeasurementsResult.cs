namespace AcudeMonitor.Domain.Entities;
public sealed record AddMeasurementsResult(
    IReadOnlyList<Guid> Accepted,
    IReadOnlyList<Guid> AlreadyExisted
);
