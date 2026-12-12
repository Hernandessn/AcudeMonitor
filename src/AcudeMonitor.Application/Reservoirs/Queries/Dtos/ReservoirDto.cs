using AcudeMonitor.Application.Common.Dtos;

namespace AcudeMonitor.Application.Reservoirs.Queries.Dtos;

public sealed record ReservoirDto(
    Guid Id,
    string Name,
    IReadOnlyList<CoordinateDto> Outline,
    string? Notes
);