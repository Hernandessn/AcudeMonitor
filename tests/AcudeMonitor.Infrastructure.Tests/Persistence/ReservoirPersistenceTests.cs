using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Tests.Fixtures;

namespace AcudeMonitor.Infrastructure.Tests.Persistence;

[Collection("MySqlCollection")]
public class ReservoirPersistenceTests
{
    private readonly MySqlFixture _fixture;

    public ReservoirPersistenceTests(MySqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Reservoir_RoundTrip_PreservesOutlineAndFields()
    {
        // Arrange - Escrita
        await using var context = _fixture.CreateContext();

        var reservoirRepository = new ReservoirRepository(context);
        var unitOfWork = new UnitOfWork(context);

        var reservoir = new Reservoir("Reservoir Test", new List<Coordinate>
        {
            new Coordinate(10, 20),
            new Coordinate(11, 21),
            new Coordinate(12, 20),
            new Coordinate(13, 22)
        }, "Reservoir used for persistence testing.");

        // Act - Persistência
        await reservoirRepository.AddAsync(reservoir, CancellationToken.None);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        // Arrange - Leitura
        await using var readContext = _fixture.CreateContext();

        var readRepository = new ReservoirRepository(readContext);

        // Act - Recuperação
        var result = await readRepository.GetByIdAsync(
            reservoir.Id,
            CancellationToken.None
        );

        // Assert
        Assert.NotNull(result);

        Assert.Equal(reservoir.Name, result.Name);
        Assert.Equal(reservoir.Notes, result.Notes);

        Assert.Equal(4, result.Outline.Count);

        for (int i = 0; i < reservoir.Outline.Count; i++)
        {
            Assert.Equal(
                reservoir.Outline[i].Latitude,
                result.Outline[i].Latitude
            );

            Assert.Equal(
                reservoir.Outline[i].Longitude,
                result.Outline[i].Longitude
            );
        }
    }
}
