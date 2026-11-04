using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Infrastructure.Persistence.Repositories;

public class ReservoirRepository : IReservoirRepository
{
    private readonly AppDbContext _dbContext;

    public ReservoirRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Reservoir reservoir, CancellationToken cancellationToken)
    {
        await _dbContext.Reservoirs.AddAsync(reservoir, cancellationToken);
    }

    public async Task<Reservoir?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Reservoirs.FindAsync(new object[] { id }, cancellationToken);
    }
}
