using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Surveys.Queries.GetSurveyById;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Enums;

namespace AcudeMonitor.Application.Tests.Surveys;

public class GetSurveyByIdQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExistingSurvey_ReturnsSurvey()
    {
        var expectedSurvey = new SurveyDto(
            Guid.NewGuid(),
            Guid.NewGuid(),
            SurveyStatus.InProgress,
            DateTimeOffset.UtcNow,
            null,
            "Equipamento de teste",
            "Observação de teste",
            5);

        var fakeService = new FakeSurveyReadService
        {
            SurveyToReturn = expectedSurvey
        };

        var handler = new GetSurveyByIdQueryHandler(fakeService);

        var query = new GetSurveyByIdQuery(expectedSurvey.Id);

        var result = await handler.Handle(
            query,
            CancellationToken.None);

        Assert.Equal(expectedSurvey, result);
        Assert.Equal(expectedSurvey.Id, fakeService.LastRequestedSurveyId);
    }

    [Fact]
    public async Task Handle_NonExistentSurvey_ThrowsNotFoundException()
    {
        var fakeService = new FakeSurveyReadService();

        var handler = new GetSurveyByIdQueryHandler(fakeService);

        var surveyId = Guid.NewGuid();
        var query = new GetSurveyByIdQuery(surveyId);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(query, CancellationToken.None));

        Assert.Equal(surveyId, fakeService.LastRequestedSurveyId);
    }
}
