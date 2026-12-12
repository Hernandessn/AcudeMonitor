using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.Dtos;
using AcudeMonitor.Application.Surveys.Queries.GetMeasurements;
using AcudeMonitor.Application.Tests.Fakes;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using AcudeMonitor.Application.Common;
namespace AcudeMonitor.Application.Tests.Surveys;

public class GetMeasurementsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ValidQuery_ReturnsMeasurementsPage()
    {
        var measurement = new MeasurementDto(
            Guid.NewGuid(),
            -4.82,
            -42.17,
            5.0,
            28.5,
            2.0,
            DateTimeOffset.UtcNow,
            false);

        var expectedPage = new PageResult<MeasurementDto>(
            new[] { measurement },
            "next-cursor");

        var fakeService = new FakeSurveyReadService
        {
            MeasurementsToReturn = expectedPage
        };

        var handler = new GetMeasurementsQueryHandler(fakeService);

        var surveyId = Guid.NewGuid();
        var cursor = MeasurementCursorCodec.Encode(DateTimeOffset.UtcNow, Guid.NewGuid());

        var query = new GetMeasurementsQuery(
            surveyId,
            50,
            cursor);

        var result = await handler.Handle(
            query,
            CancellationToken.None);

        Assert.Same(expectedPage, result);
        Assert.Equal(surveyId, fakeService.LastMeasurementsSurveyId);
        Assert.Equal(50, fakeService.LastPageSize);
        Assert.Equal(cursor, fakeService.LastCursor);
    }

    [Fact]
    public async Task Handle_QueryWithoutCursor_ForwardsNullCursor()
    {
        var expectedPage = new PageResult<MeasurementDto>(
            Array.Empty<MeasurementDto>(),
            null);

        var fakeService = new FakeSurveyReadService
        {
            MeasurementsToReturn = expectedPage
        };

        var handler = new GetMeasurementsQueryHandler(fakeService);

        var surveyId = Guid.NewGuid();

        var query = new GetMeasurementsQuery(surveyId);

        var result = await handler.Handle(
            query,
            CancellationToken.None);

        Assert.Same(expectedPage, result);
        Assert.Equal(surveyId, fakeService.LastMeasurementsSurveyId);
        Assert.Equal(100, fakeService.LastPageSize);
        Assert.Null(fakeService.LastCursor);
    }

    [Fact]
    public async Task Handle_QueryWithEmptyCursor_ForwardsNullCursor()
    {
        var fakeService = new FakeSurveyReadService
        {
            MeasurementsToReturn = new PageResult<MeasurementDto>(
            Array.Empty<MeasurementDto>(), null)
        };

        var handler = new GetMeasurementsQueryHandler(fakeService);

        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            "");

        await handler.Handle(
            query,
            CancellationToken.None);

        Assert.Null(fakeService.LastCursor);
    }

    [Fact]
    public async Task Handle_InvalidCursor_ThrowsValidationExceptionWithoutCallingService()
    {
        var fakeService = new FakeSurveyReadService();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddApplication();
        services.AddSingleton<ISurveyReadService>(fakeService);

        using var serviceProvider = services.BuildServiceProvider();

        var sender = serviceProvider.GetRequiredService<ISender>();

        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            "!!!");

        await Assert.ThrowsAsync<ValidationException>(
            () => sender.Send(query, CancellationToken.None));

        Assert.Null(fakeService.LastMeasurementsSurveyId);
        Assert.Null(fakeService.LastPageSize);
        Assert.Null(fakeService.LastCursor);
    }

    [Fact]
    public async Task Handle_NonExistentSurvey_ThrowsNotFoundException()
    {
        var fakeService = new FakeSurveyReadService();
        var handler = new GetMeasurementsQueryHandler(fakeService);
        var surveyId = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetMeasurementsQuery(surveyId), CancellationToken.None));

        Assert.Equal(surveyId, fakeService.LastMeasurementsSurveyId);
    }
}
