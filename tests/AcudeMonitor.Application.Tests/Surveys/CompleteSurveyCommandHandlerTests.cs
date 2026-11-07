using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.Exceptions;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Application.Tests.Surveys;

public class CompleteSurveyCommandHandlerTests
{
    private static readonly DateTimeOffset StartedAt =
        new(2026, 11, 6, 12, 30, 0, TimeSpan.Zero);

    private static Survey SurveyWithMeasurement()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        survey.AddMeasurement(new Measurement(
            Guid.NewGuid(),
            new Coordinate(10, 20),
            new Depth(5),
            25.0,
            10.0,
            StartedAt.AddMinutes(5)));
        return survey;
    }

    private static (CompleteSurveyCommandHandler Handler, FakeUnitOfWork Uow) Build(Survey? survey)
    {
        var repo = new FakeSurveyRepository();
        if (survey is not null)
            repo.SetSurvey(survey);

        var uow = new FakeUnitOfWork();
        return (new CompleteSurveyCommandHandler(repo, uow), uow);
    }

    [Fact]
    public async Task Handle_ValidCommand_CompletesAndSaves()
    {
        var survey = SurveyWithMeasurement();
        var completedAt = StartedAt.AddHours(1);
        var (handler, uow) = Build(survey);

        var response = await handler.Handle(
            new CompleteSurveyCommand(survey.Id, completedAt),
            CancellationToken.None);

        Assert.Equal(survey.Id, response.SurveyId);
        Assert.Equal(SurveyStatus.Completed, response.Status);
        Assert.Equal(completedAt, response.CompletedAt);
        Assert.Equal(SurveyStatus.Completed, survey.Status);
        Assert.True(uow.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Handle_SurveyNotFound_ThrowsNotFoundAndDoesNotSave()
    {
        var (handler, uow) = Build(null);
        var missingId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new CompleteSurveyCommand(missingId, StartedAt.AddHours(1)),
                CancellationToken.None));

        Assert.Contains(missingId.ToString(), ex.Message);
        Assert.False(uow.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Handle_SurveyWithoutMeasurements_ThrowsDomainExceptionAndDoesNotSave()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        var (handler, uow) = Build(survey);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(
                new CompleteSurveyCommand(survey.Id, StartedAt.AddHours(1)),
                CancellationToken.None));

        Assert.Contains("sem medições", ex.Message);
        Assert.False(uow.SaveChangesWasCalled);
        Assert.Equal(SurveyStatus.InProgress, survey.Status);
    }

    [Fact]
    public async Task Handle_AlreadyCompleted_ThrowsDomainExceptionAndDoesNotSave()
    {
        var survey = SurveyWithMeasurement();
        survey.Complete(StartedAt.AddHours(1));
        var (handler, uow) = Build(survey);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(
                new CompleteSurveyCommand(survey.Id, StartedAt.AddHours(2)),
                CancellationToken.None));

        Assert.Contains("em andamento", ex.Message);
        Assert.False(uow.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Handle_CompletedBeforeStart_ThrowsDomainExceptionAndDoesNotSave()
    {
        var survey = SurveyWithMeasurement();
        var (handler, uow) = Build(survey);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(
                new CompleteSurveyCommand(survey.Id, StartedAt.AddMinutes(-1)),
                CancellationToken.None));

        Assert.Contains("antes do início", ex.Message);
        Assert.False(uow.SaveChangesWasCalled);
        Assert.Equal(SurveyStatus.InProgress, survey.Status);
    }
}