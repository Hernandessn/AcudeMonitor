using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Domain.Entities;

namespace AcudeMonitor.Application.Tests.Fakes;

public class FakeSurveyRepository : ISurveyRepository
{
    public Survey? SurveyToReturn { get; private set; }
    public void SetSurvey(Survey survey)
    {
        SurveyToReturn = survey;
    }
    public Task AddAsync(Survey survey, CancellationToken cancellationToken)
    {
        SurveyToReturn = survey;
        return Task.CompletedTask;
    }
    public Task<Survey?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        if (SurveyToReturn is not null && SurveyToReturn.Id == id)
            return Task.FromResult<Survey?>(SurveyToReturn);

        return Task.FromResult<Survey?>(null);
    }
}
