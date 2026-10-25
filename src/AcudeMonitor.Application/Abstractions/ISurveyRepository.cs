using AcudeMonitor.Domain.Entities;
namespace AcudeMonitor.Application.Abstractions;

public interface ISurveyRepository
{
    Task<Survey?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);
}