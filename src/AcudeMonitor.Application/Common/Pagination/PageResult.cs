namespace AcudeMonitor.Application.Common.Pagination;

public sealed record PageResult<T>(
    IReadOnlyList<T> Items,
    string? NextCursor
);
