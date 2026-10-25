using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using MediatR;

namespace AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;

public class CreateReservoirCommandHandler : IRequestHandler<CreateReservoirCommand, CreateReservoirResponse>
{
    private readonly IReservoirRepository _reservoirRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateReservoirCommandHandler(IReservoirRepository reservoirRepository, IUnitOfWork unitOfWork)
    {
        _reservoirRepository = reservoirRepository;
        _unitOfWork = unitOfWork;
    }
    public async Task<CreateReservoirResponse> Handle(CreateReservoirCommand command, CancellationToken cancellationToken)
    {
        var coordinates = command.Outline
        .Select(coordinate => new Coordinate(
            coordinate.Latitude,
            coordinate.Longitude))
        .ToList();

        var reservoir = new Reservoir(
            command.Name,
            coordinates,
            command.Notes
        );

        await _reservoirRepository.AddAsync(reservoir, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateReservoirResponse(
            reservoir.Id,
            reservoir.Name);
    }
}
