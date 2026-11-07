using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Infrastructure.Tests.Support;

public class BarrierSurveyRepository : ISurveyRepository
{
    private readonly ISurveyRepository _inner;
    private readonly Barrier _barrier;
    private bool _synchronized;

    public BarrierSurveyRepository(ISurveyRepository inner, Barrier barrier)
    {
        _inner = inner;
        _barrier = barrier;
    }

    public Task AddAsync(Survey survey, CancellationToken cancellationToken)
        => _inner.AddAsync(survey, cancellationToken);

    public async Task<Survey?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var survey = await _inner.GetByIdAsync(id, cancellationToken);


        if (!_synchronized)
        {
            _synchronized = true; // only the first load waits; retries must not block
            if (!_barrier.SignalAndWait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("Barrier timed out.");
        }

        return survey;
    }
}