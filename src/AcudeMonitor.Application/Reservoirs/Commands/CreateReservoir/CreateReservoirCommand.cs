using MediatR;

namespace AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
public record CreateReservoirCommand(
    string Name,
    IReadOnlyList<CoordinateInput> Outline,
    string? Notes = null
) : IRequest<CreateReservoirResponse>;
