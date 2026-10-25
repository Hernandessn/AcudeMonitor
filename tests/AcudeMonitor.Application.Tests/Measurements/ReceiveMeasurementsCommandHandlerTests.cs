using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Exceptions;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Application.Tests.Measurements;

public class ReceiveMeasurementsCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_AddsMeasurementsAndReturnsAcceptedIds()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var survey = new Survey(Guid.NewGuid(), DateTimeOffset.Now, null, null);
        fakeRepository.SetSurvey(survey);

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput> { input });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(new[] { input.Id }, result.Accepted);
        Assert.Empty(result.AlreadyExisted);
        Assert.Single(survey.Measurements);
        Assert.True(fakeUnitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Handle_NonExistentSurvey_ThrowsException()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            Guid.NewGuid(),
            new List<MeasurementInput> { input });

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(command, CancellationToken.None));
    }
    [Fact]
    public async Task Handle_NonExistentSurvey_DoesNotSaveChanges()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            Guid.NewGuid(),
            new List<MeasurementInput> { input });

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }
    [Fact]
    public async Task Handle_InvalidMeasurement_ThrowsDomainException()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var survey = new Survey(Guid.NewGuid(), DateTimeOffset.UtcNow);
        fakeRepository.SetSurvey(survey);

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -100,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput> { input });

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));
    }
    [Fact]
    public async Task Handle_InvalidMeasurement_DoesNotSaveChanges()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var survey = new Survey(Guid.NewGuid(), DateTimeOffset.UtcNow);
        fakeRepository.SetSurvey(survey);

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -100,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput> { input });

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }
    [Fact]
    public async Task Handle_AlreadyExistingMeasurement_ReturnsAlreadyExistedId()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var survey = new Survey(Guid.NewGuid(), DateTimeOffset.UtcNow);
        fakeRepository.SetSurvey(survey);

        var measurementId = Guid.NewGuid();

        survey.AddMeasurement(new Measurement(
            measurementId,
            new Coordinate(-4.82, -42.17),
            new Depth(5.0),
            28.5,
            2.0,
            DateTimeOffset.UtcNow));

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            measurementId,
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput> { input });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Contains(measurementId, result.AlreadyExisted);
        Assert.Empty(result.Accepted);
        Assert.Single(survey.Measurements);
        Assert.True(fakeUnitOfWork.SaveChangesWasCalled);
    }
    [Fact]
    public async Task Handle_EmptyMeasurements_ThrowsDomainException()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var survey = new Survey(Guid.NewGuid(), DateTimeOffset.UtcNow);
        fakeRepository.SetSurvey(survey);

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput>());

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }
    [Fact]
    public async Task Handle_CompletedSurvey_ThrowsDomainException()
    {
        var fakeRepository = new FakeSurveyRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var now = DateTimeOffset.UtcNow;
        var survey = new Survey(
            Guid.NewGuid(),
            now.AddMinutes(-1));

        survey.AddMeasurements(new[]
        {
        new Measurement(
            Guid.NewGuid(),
            new Coordinate(-4.82, -42.17),
            new Depth(5.0),
            28.5,
            2.0,
            now.AddMinutes(-1))
    });

        survey.Complete(now);
        fakeRepository.SetSurvey(survey);

        var handler = new ReceiveMeasurementsCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var input = new MeasurementInput(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            now);

        var command = new ReceiveMeasurementsCommand(
            survey.Id,
            new List<MeasurementInput> { input });

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }
}
