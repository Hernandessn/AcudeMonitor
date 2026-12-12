using AcudeMonitor.Application.Common.Pagination;
using AcudeMonitor.Application.Surveys.Queries.GetMeasurements;

namespace AcudeMonitor.Application.Tests.Surveys;

public class GetMeasurementsQueryValidatorTests
{
    private readonly GetMeasurementsQueryValidator _validator = new();

    [Fact]
    public void Validate_WhenQueryIsValid_ShouldPass()
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            null);

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenSurveyIdIsEmpty_ShouldFail()
    {
        var query = new GetMeasurementsQuery(
            Guid.Empty,
            100,
            null);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.SurveyId));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(1000)]
    public void Validate_WhenPageSizeIsWithinRange_ShouldPass(int pageSize)
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            pageSize,
            null);

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    public void Validate_WhenPageSizeIsOutsideRange_ShouldFail(int pageSize)
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            pageSize,
            null);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.PageSize));
    }

    [Fact]
    public void Validate_WhenCursorIsNull_ShouldPass()
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            null);

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenCursorIsValid_ShouldPass()
    {
        var cursor = MeasurementCursorCodec.Encode(
            DateTimeOffset.UtcNow,
            Guid.NewGuid());

        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            cursor);

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenCursorIsMalformed_ShouldFail()
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            "!!!");

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.Cursor));
    }

    [Fact]
    public void GetMeasurementsQuery_WhenPageSizeIsOmitted_ShouldUseDefaultValue()
    {
        var query = new GetMeasurementsQuery(Guid.NewGuid());

        Assert.Equal(100, query.PageSize);
    }


    [Fact]
    public void Validate_WhenCursorIsEmpty_ShouldPass()
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            "");

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenCursorExceedsMaximumLength_ShouldFail()
    {
        var cursor = new string('a', MeasurementCursorCodec.MaxLength + 1);

        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            cursor);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.Cursor));
    }

    [Fact]
    public void Validate_WhenCursorContainsOnlyWhitespace_ShouldFail()
    {
        var query = new GetMeasurementsQuery(
            Guid.NewGuid(),
            100,
            "   ");

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.Cursor));
    }

}