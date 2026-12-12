using AcudeMonitor.Application.Reservoirs.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;

public sealed record GetReservoirQuery(
    Guid ReservoirId
) : IRequest<ReservoirDto>;