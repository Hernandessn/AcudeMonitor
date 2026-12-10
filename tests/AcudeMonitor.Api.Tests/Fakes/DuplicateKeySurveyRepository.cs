using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Exceptions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Api.Tests.Fakes;

public sealed class DuplicateKeySurveyRepository : ISurveyRepository
{
    public Task AddAsync(
        Survey survey,
        CancellationToken cancellationToken)
    {
        throw new DuplicateKeyException(
            "segredo-duplicidade-xyz: duplicate entry in internal database");
    }

    public Task<Survey?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Task.FromResult<Survey?>(null);
    }
}
