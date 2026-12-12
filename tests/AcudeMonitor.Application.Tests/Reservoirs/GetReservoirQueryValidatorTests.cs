using AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;

namespace AcudeMonitor.Application.Tests.Reservoirs;

public class GetReservoirQueryValidatorTests
{
    private readonly GetReservoirQueryValidator _validator = new();

    [Fact]
    public void Validate_WhenReservoirIdIsValid_ShouldPass()
    {
        var query = new GetReservoirQuery(Guid.NewGuid());

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenReservoirIdIsEmpty_ShouldFail()
    {
        var query = new GetReservoirQuery(Guid.Empty);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.ReservoirId)
                && error.ErrorMessage == "O identificador do reservatório é obrigatório.");
    }
}
