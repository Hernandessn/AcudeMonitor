using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Application.Tests.Fakes;
public class FakeReservoirRepository : IReservoirRepository
{
    public Reservoir? ReservoirAdded { get; private set; }

    public Task AddAsync(Reservoir reservoir, CancellationToken cancellationToken)
    {
        ReservoirAdded = reservoir;
        return Task.CompletedTask;
    }

    public Task<Reservoir?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        if (ReservoirAdded?.Id == id)
        {
            return Task.FromResult<Reservoir?>(ReservoirAdded);
        }

        return Task.FromResult<Reservoir?>(null);
    }
}
