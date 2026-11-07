using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.Enums;
using AcudeMonitor.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AcudeMonitor.Application.Tests.Pipeline;

public class ApplicationPipelineTests
{
    private static readonly DateTimeOffset StartedAt =
        new(2026, 11, 6, 12, 30, 0, TimeSpan.Zero);

    private readonly FakeSurveyRepository _surveyRepository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ISender _sender;

    public ApplicationPipelineTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddSingleton<ISurveyRepository>(_surveyRepository);
        services.AddSingleton<IUnitOfWork>(_unitOfWork);
        _sender = services.BuildServiceProvider().GetRequiredService<ISender>();
    }

    private static MeasurementInput ValidInput(int i = 0) =>
        new(Guid.NewGuid(), 10 + i % 10, 20 + i % 10, 5, 25.0, 10.0,
            StartedAt.AddMinutes(i + 1));

    [Fact]
    public async Task ReceiveMeasurements_InvalidBatch_ThrowsValidationAndHandlerDoesNotRun()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        _surveyRepository.SetSurvey(survey);

        var invalid = new MeasurementInput(
            Guid.Empty, 10, 20, 5, 25.0, 10.0, StartedAt.AddMinutes(1));

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _sender.Send(new ReceiveMeasurementsCommand(survey.Id, [invalid])));

        Assert.NotEmpty(ex.Errors);
        Assert.Equal(0, _surveyRepository.GetByIdCallCount);
        Assert.False(_unitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task ReceiveMeasurements_1001Items_IsRejected()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        _surveyRepository.SetSurvey(survey);

        var inputs = Enumerable.Range(0, 1001).Select(ValidInput).ToList();

        await Assert.ThrowsAsync<ValidationException>(() =>
            _sender.Send(new ReceiveMeasurementsCommand(survey.Id, inputs)));

        Assert.Equal(0, _surveyRepository.GetByIdCallCount);
    }

    [Fact]
    public async Task ReceiveMeasurements_1000Items_PassesThePipeline()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        _surveyRepository.SetSurvey(survey);

        var inputs = Enumerable.Range(0, 1000).Select(ValidInput).ToList();

        var response = await _sender.Send(
            new ReceiveMeasurementsCommand(survey.Id, inputs));

        Assert.Equal(1000, response.Accepted.Count);
        Assert.True(_unitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task ReceiveMeasurements_ValidBatch_ReachesTheHandler()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        _surveyRepository.SetSurvey(survey);

        var response = await _sender.Send(
            new ReceiveMeasurementsCommand(survey.Id, [ValidInput()]));

        Assert.Single(response.Accepted);
        Assert.Equal(1, _surveyRepository.GetByIdCallCount);
        Assert.True(_unitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task CompleteSurvey_Valid_IsDiscoveredAndCompletes()
    {
        var survey = new Survey(Guid.NewGuid(), StartedAt);
        survey.AddMeasurement(new Measurement(
            Guid.NewGuid(), new Coordinate(10, 20), new Depth(5),
            25.0, 10.0, StartedAt.AddMinutes(5)));
        _surveyRepository.SetSurvey(survey);

        var response = await _sender.Send(
            new CompleteSurveyCommand(survey.Id, StartedAt.AddHours(1)));

        Assert.Equal(SurveyStatus.Completed, response.Status);
        Assert.True(_unitOfWork.SaveChangesWasCalled);
    }

    [Fact]
    public async Task CompleteSurvey_EmptyId_ThrowsValidationAndHandlerDoesNotRun()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sender.Send(new CompleteSurveyCommand(Guid.Empty, StartedAt.AddHours(1))));

        Assert.Equal(0, _surveyRepository.GetByIdCallCount);
    }
}