using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Application.Tests.Fakes;

public class FakeSurveyRepository : ISurveyRepository
{
    private readonly List<Survey> _sequence = [];

    public Survey? SurveyToReturn { get; private set; }
    public int GetByIdCallCount { get; private set; }

    public void SetSurvey(Survey survey)
    {
        SurveyToReturn = survey;
    }

    // Simulates reloads returning a different instance (the survey as it is in
    // the database after another request committed). In this mode the id check
    // is skipped, because two Survey instances cannot share an Id without reflection.
    public void SetSurveySequence(params Survey[] surveys)
    {
        _sequence.Clear();
        _sequence.AddRange(surveys);
    }

    public Task AddAsync(Survey survey, CancellationToken cancellationToken)
    {
        SurveyToReturn = survey;
        return Task.CompletedTask;
    }

    public Task<Survey?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        GetByIdCallCount++;

        if (_sequence.Count > 0)
        {
            var index = Math.Min(GetByIdCallCount - 1, _sequence.Count - 1);
            return Task.FromResult<Survey?>(_sequence[index]);
        }

        if (SurveyToReturn is not null && SurveyToReturn.Id == id)
            return Task.FromResult<Survey?>(SurveyToReturn);

        return Task.FromResult<Survey?>(null);
    }
}