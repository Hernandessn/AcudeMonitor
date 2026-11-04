using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcudeMonitor.Infrastructure.Persistence.Repositories;
public class SurveyRepository : ISurveyRepository
{
    private readonly AppDbContext _dbContext;

    public SurveyRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(Survey survey, CancellationToken cancellationToken)
    {
        return _dbContext.Surveys.AddAsync(survey, cancellationToken).AsTask();
    }

    public async Task<Survey?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Surveys
               .Include(s => s.Measurements)
               .SingleOrDefaultAsync(
                   s => s.Id == id,
                   cancellationToken);
    }
}
