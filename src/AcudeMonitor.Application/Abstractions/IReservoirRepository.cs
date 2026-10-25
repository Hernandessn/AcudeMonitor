using AcudeMonitor.Domain.Entities;
namespace AcudeMonitor.Application.Abstractions;

public interface IReservoirRepository
{
    Task AddAsync(Reservoir reservoir, CancellationToken cancellationToken);
    Task<Reservoir?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
