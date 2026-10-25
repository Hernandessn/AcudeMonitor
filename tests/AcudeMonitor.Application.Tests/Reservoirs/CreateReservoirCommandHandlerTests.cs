using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Exceptions;

namespace AcudeMonitor.Application.Tests.Reservoirs;

public class CreateReservoirCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_AddsReservoirAndReturnsId()
    {
        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new CreateReservoirCommandHandler(fakeRepository, fakeUnitOfWork);

        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21),
            new CoordinateInput(12, 20)
        };

        var command = new CreateReservoirCommand("Exemplo", outline, null);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(fakeRepository.ReservoirAdded);

        Assert.True(fakeUnitOfWork.SaveChangesWasCalled);

        Assert.Equal(
            fakeRepository.ReservoirAdded.Id,
            result.Id);
    }
    [Fact]
    public async Task Handle_InvalidOutline_ThrowsDomainException()
    {
        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new CreateReservoirCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var outline = new List<CoordinateInput>
        {
        new CoordinateInput(10, 20),
        new CoordinateInput(12, 20)
        };

        var command = new CreateReservoirCommand("Exemplo", outline, null);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_InvalidOutline_DoesNotSaveChanges()
    {
        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new CreateReservoirCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var outline = new List<CoordinateInput>
    {
        new CoordinateInput(10, 20),
        new CoordinateInput(12, 20)
    };

        var command = new CreateReservoirCommand("Exemplo", outline, null);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(command, CancellationToken.None));

        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Handle_ValidCommand_MapsCoordinatesCorrectly()
    {
        // Arrange
        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        var handler = new CreateReservoirCommandHandler(
            fakeRepository,
            fakeUnitOfWork);

        var outline = new List<CoordinateInput>
        {
            new CoordinateInput(10, 20),
            new CoordinateInput(11, 21),
            new CoordinateInput(12, 20)
        };

        var command = new CreateReservoirCommand(
            "Exemplo",
            outline,
            null);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(fakeRepository.ReservoirAdded);

        var reservoir = fakeRepository.ReservoirAdded!;

        Assert.True(fakeUnitOfWork.SaveChangesWasCalled);

        var coordinates = reservoir.Outline;

        Assert.Equal(3, coordinates.Count);

        Assert.Equal(10, coordinates[0].Latitude);
        Assert.Equal(20, coordinates[0].Longitude);

        Assert.Equal(11, coordinates[1].Latitude);
        Assert.Equal(21, coordinates[1].Longitude);

        Assert.Equal(12, coordinates[2].Latitude);
        Assert.Equal(20, coordinates[2].Longitude);
    }
}
