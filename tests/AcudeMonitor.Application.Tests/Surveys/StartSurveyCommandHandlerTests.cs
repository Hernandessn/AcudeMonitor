using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Surveys.Commands.StartSurvey;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Application.Tests.Surveys;

public class StartSurveyCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateSurveyAndSaveChanges()
    {
        // Arrange
        var reservoirRepository = new FakeReservoirRepository();
        var surveyRepository = new FakeSurveyRepository();
        var unitOfWork = new FakeUnitOfWork();

        var reservoir = CreateValidReservoir();
        await reservoirRepository.AddAsync(
            reservoir,
            CancellationToken.None);

        var handler = new StartSurveyCommandHandler(
            reservoirRepository,
            surveyRepository,
            unitOfWork);

        var startedAt = DateTimeOffset.UtcNow;

        var command = new StartSurveyCommand(
            reservoir.Id,
            startedAt,
            "GPS",
            "Levantamento inicial");

        // Act
        var response = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal(reservoir.Id, response.ReservoirId);
        Assert.Equal(SurveyStatus.InProgress, response.Status);
        Assert.Equal(startedAt, response.StartedAt);
        Assert.True(unitOfWork.SaveChangesWasCalled);

        Assert.NotNull(surveyRepository.SurveyToReturn);
        Assert.Equal(response.Id, surveyRepository.SurveyToReturn.Id);
    }

    [Fact]
    public async Task Handle_NonexistentReservoir_ShouldThrowNotFoundException()
    {
        // Arrange
        var reservoirRepository = new FakeReservoirRepository();
        var surveyRepository = new FakeSurveyRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new StartSurveyCommandHandler(
            reservoirRepository,
            surveyRepository,
            unitOfWork);

        var command = new StartSurveyCommand(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(unitOfWork.SaveChangesWasCalled);
    }

    private static Reservoir CreateValidReservoir()
    {
        return new Reservoir(
            "Açude de teste",
            new List<Coordinate>
            {
                new(-5.0, -42.0),
                new(-5.1, -42.1),
                new(-5.2, -42.0)
            });
    }
}