using AcudeMonitor.Application.Exceptions;
using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;

public class ReceiveMeasurementsRetryTests
{
    private static readonly DateTimeOffset StartedAt = new(2026, 11, 6, 12, 30, 0, TimeSpan.Zero);

    private static List<MeasurementInput> Inputs() =>
        Enumerable.Range(0, 2)
            .Select(i => new MeasurementInput(
                Guid.NewGuid(), 10 + i, 20 + i, 5, 25.0, 10.0, StartedAt.AddMinutes(i + 1)))
            .ToList();

    private static Survey SurveyWith(IEnumerable<MeasurementInput> inputs)
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        survey.AddMeasurements(inputs.Select(i => new Measurement(
            i.Id, new Coordinate(i.Latitude, i.Longitude), new Depth(i.DepthMeters),
            i.TemperatureC, i.TurbidityNtu, i.MeasuredAt)));
        return survey;
    }

    [Fact]
    public async Task Conflict_Once_ReloadsAndReportsAlreadyExisted()
    {
        var inputs = Inputs();
        var firstLoad = new Survey(Guid.NewGuid(), StartedAt);   // empty: loaded before the other request committed
        var secondLoad = SurveyWith(inputs);                      // after the other request committed
        var repo = new FakeSurveyRepository();
        repo.SetSurveySequence(firstLoad, secondLoad);
        var uow = new FakeUnitOfWork { ConflictsToThrow = 1 };
        var handler = new ReceiveMeasurementsCommandHandler(repo, uow);

        var response = await handler.Handle(
            new ReceiveMeasurementsCommand(firstLoad.Id, inputs), CancellationToken.None);

        Assert.Equal(2, repo.GetByIdCallCount);
        Assert.Equal(2, uow.SaveChangesCallCount);
        Assert.Empty(response.Accepted);
        Assert.Equal(2, response.AlreadyExisted.Count);
    }

    [Fact]
    public async Task Conflict_Always_ThrowsAfterMaxAttempts()
    {
        var inputs = Inputs();
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        var repo = new FakeSurveyRepository();
        repo.SetSurveySequence(
            survey, new Survey(Guid.NewGuid(), StartedAt), new Survey(Guid.NewGuid(), StartedAt));
        var uow = new FakeUnitOfWork { ConflictsToThrow = int.MaxValue };
        var handler = new ReceiveMeasurementsCommandHandler(repo, uow);

        await Assert.ThrowsAsync<DuplicateKeyException>(() =>
            handler.Handle(new ReceiveMeasurementsCommand(survey.Id, inputs), CancellationToken.None));

        Assert.Equal(3, uow.SaveChangesCallCount);
        Assert.Equal(3, repo.GetByIdCallCount);
    }

    [Fact]
    public async Task OtherException_IsNotRetried()
    {
        var inputs = Inputs();
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        var repo = new FakeSurveyRepository();
        repo.SetSurvey(survey);
        var uow = new FakeUnitOfWork { ExceptionToThrow = new InvalidOperationException("boom") };
        var handler = new ReceiveMeasurementsCommandHandler(repo, uow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new ReceiveMeasurementsCommand(survey.Id, inputs), CancellationToken.None));

        Assert.Equal(1, uow.SaveChangesCallCount);
        Assert.Equal(1, repo.GetByIdCallCount);
    }

    [Fact]
    public async Task NoConflict_SavesOnce()
    {
        var inputs = Inputs();
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        var repo = new FakeSurveyRepository();
        repo.SetSurvey(survey);
        var uow = new FakeUnitOfWork();
        var handler = new ReceiveMeasurementsCommandHandler(repo, uow);

        var response = await handler.Handle(
            new ReceiveMeasurementsCommand(survey.Id, inputs), CancellationToken.None);

        Assert.Equal(1, uow.SaveChangesCallCount);
        Assert.Equal(2, response.Accepted.Count);
        Assert.Empty(response.AlreadyExisted);
    }
}