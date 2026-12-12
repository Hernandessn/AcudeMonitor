
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;
using AcudeMonitor.Application.Tests.Fakes;
using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Application.Tests.Reservoirs;

public class GetReservoirQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExistingReservoir_ReturnsReservoirWithCorrectData()
    {
        var outline = new List<Coordinate>
        {
            new(-4.82, -42.17),
            new(-4.83, -42.18),
            new(-4.84, -42.19)
        };

        var reservoir = new Reservoir(
            "Açude Teste",
            outline,
            "Observação de teste");

        var fakeRepository = new FakeReservoirRepository();
        await fakeRepository.AddAsync(reservoir, CancellationToken.None);

        var handler = new GetReservoirQueryHandler(fakeRepository);

        var query = new GetReservoirQuery(reservoir.Id);

        var result = await handler.Handle(
            query,
            CancellationToken.None);

        Assert.Equal(reservoir.Id, result.Id);
        Assert.Equal("Açude Teste", result.Name);
        Assert.Equal("Observação de teste", result.Notes);

        Assert.Equal(3, result.Outline.Count);

        for (var i = 0; i < outline.Count; i++)
        {
            Assert.Equal(outline[i].Latitude, result.Outline[i].Latitude);
            Assert.Equal(outline[i].Longitude, result.Outline[i].Longitude);
        }
    }

    [Fact]
    public async Task Handle_NonExistentReservoir_ThrowsNotFoundException()
    {
        var fakeRepository = new FakeReservoirRepository();

        var handler = new GetReservoirQueryHandler(fakeRepository);

        var query = new GetReservoirQuery(Guid.NewGuid());

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(query, CancellationToken.None));
    }
}
