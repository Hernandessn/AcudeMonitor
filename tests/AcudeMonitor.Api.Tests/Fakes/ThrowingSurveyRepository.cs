using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Api.Tests.Fakes;

public sealed class ThrowingSurveyRepository : ISurveyRepository
{
    public Task AddAsync(Survey survey, CancellationToken cancellationToken)
    {
        throw new NotSupportedException(
            "AddAsync não deveria ser chamado neste teste.");
    }

    public Task<Survey?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("segredo-interno-xyz");
    }
}
