using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Common.Dtos;
using AcudeMonitor.Application.Reservoirs.Queries.Dtos;
using MediatR;

namespace AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;

public sealed class GetReservoirQueryHandler
    : IRequestHandler<GetReservoirQuery, ReservoirDto>
{
    private readonly IReservoirRepository _reservoirRepository;

    public GetReservoirQueryHandler(
        IReservoirRepository reservoirRepository)
    {
        _reservoirRepository = reservoirRepository;
    }

    public async Task<ReservoirDto> Handle(
        GetReservoirQuery query,
        CancellationToken cancellationToken)
    {
        var reservoir = await _reservoirRepository.GetByIdAsync(
            query.ReservoirId,
            cancellationToken);

        if (reservoir is null)
        {
            throw new NotFoundException(
                $"Reservoir with ID '{query.ReservoirId}' was not found.");
        }

        var outline = reservoir.Outline
            .Select(point => new CoordinateDto(
                point.Latitude,
                point.Longitude))
            .ToList();

        return new ReservoirDto(
            reservoir.Id,
            reservoir.Name,
            outline,
            reservoir.Notes);
    }
}