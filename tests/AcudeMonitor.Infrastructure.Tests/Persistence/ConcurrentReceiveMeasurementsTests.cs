using AcudeMonitor.Application.Measurements.Commands.ReceiveMeasurements;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Tests.Fixtures;
using AcudeMonitor.Infrastructure.Tests.Support;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class ConcurrentReceiveMeasurementsTests
{
    private readonly MySqlFixture _fixture;

    public ConcurrentReceiveMeasurementsTests(MySqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task ConcurrentSameBatch_DoesNotDuplicateNorFail()
    {
        for (var round = 0; round < 10; round++)
        {
            var surveyId = await CreateSurveyAsync();
            var startedAt = new DateTimeOffset(2026, 11, 6, 12, 30, 0, TimeSpan.Zero);

            var inputs = Enumerable.Range(0, 3)
                .Select(i => new MeasurementInput(
                    Guid.NewGuid(), 10 + i, 20 + i, 5 + i, 25.0, 10.0,
                    startedAt.AddMinutes(i + 1)))
                .ToList();

            var command = new ReceiveMeasurementsCommand(surveyId, inputs);
            using var barrier = new Barrier(2);

            Task<ReceiveMeasurementsResponse> Send() => Task.Run(async () =>
            {
                await using var context = _fixture.CreateContext();
                var handler = new ReceiveMeasurementsCommandHandler(
                    new BarrierSurveyRepository(new SurveyRepository(context), barrier),
                    new UnitOfWork(context));
                return await handler.Handle(command, CancellationToken.None);
            });

            var responses = await Task.WhenAll(Send(), Send());

            // exactly one request inserted the 3 rows, the other saw them as existing
            Assert.Equal(3, responses.Sum(r => r.Accepted.Count));
            Assert.Equal(3, responses.Sum(r => r.AlreadyExisted.Count));

            await using var readContext = _fixture.CreateContext();
            var survey = await new SurveyRepository(readContext)
                .GetByIdAsync(surveyId, CancellationToken.None);

            Assert.NotNull(survey);
            Assert.Equal(3, survey.Measurements.Count);
        }
    }

    private async Task<Guid> CreateSurveyAsync()
    {
        await using var context = _fixture.CreateContext();
        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new(10, 20), new(11, 21), new(12, 20), new(13, 22)
        }, null);
        var survey = new Survey(reservoir.Id, new DateTimeOffset(2026, 11, 6, 12, 30, 0, TimeSpan.Zero));

        await new ReservoirRepository(context).AddAsync(reservoir, CancellationToken.None);
        await new SurveyRepository(context).AddAsync(survey, CancellationToken.None);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken.None);
        return survey.Id;
    }
}