using AcudeMonitor.Domain.Entities;
namespace AcudeMonitor.Application.Abstractions;

public interface ISurveyRepository
{
    Task AddAsync(Survey survey, CancellationToken cancellationToken);
    Task<Survey?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);
}