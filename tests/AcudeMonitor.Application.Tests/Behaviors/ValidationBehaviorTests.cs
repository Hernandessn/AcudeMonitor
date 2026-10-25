
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using FluentValidation;

namespace AcudeMonitor.Application.Tests.Behaviors;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Send_InvalidCommand_ThrowsValidationExceptionBeforeHandler()
    {
        var services = new ServiceCollection();

        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        services.AddLogging();
        services.AddApplication();

        services.AddSingleton<IReservoirRepository>(fakeRepository);
        services.AddSingleton<IUnitOfWork>(fakeUnitOfWork);

        var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var command = new CreateReservoirCommand(
            "Reservatório inválido",
            new List<CoordinateInput>
            {
                new CoordinateInput(-5.0, -42.0),
                new CoordinateInput(-5.1, -42.1)
            });

        await Assert.ThrowsAsync<ValidationException>(
            () => sender.Send(command));

        Assert.Null(fakeRepository.ReservoirAdded);
        Assert.False(fakeUnitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task Send_ValidCommand_ExecutesHandlerAndSavesChanges()
    {
        var services = new ServiceCollection();

        var fakeRepository = new FakeReservoirRepository();
        var fakeUnitOfWork = new FakeUnitOfWork();

        services.AddLogging();
        services.AddApplication();

        services.AddSingleton<IReservoirRepository>(fakeRepository);
        services.AddSingleton<IUnitOfWork>(fakeUnitOfWork);

        var provider = services.BuildServiceProvider();
        var sender = provider.GetRequiredService<ISender>();

        var command = new CreateReservoirCommand(
            "Açude Exemplo",
            new List<CoordinateInput>
            {
                new CoordinateInput(-5.0, -42.0),
                new CoordinateInput(-5.1, -42.1),
                new CoordinateInput(-5.2, -42.0)
            });

        var response = await sender.Send(command);

        Assert.NotNull(response);
        Assert.NotNull(fakeRepository.ReservoirAdded);
        Assert.True(fakeUnitOfWork.SaveChangesWasCalled);
    }
}
