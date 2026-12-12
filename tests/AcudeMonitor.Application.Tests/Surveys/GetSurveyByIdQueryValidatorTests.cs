using AcudeMonitor.Application.Surveys.Queries.GetSurveyById;

namespace AcudeMonitor.Application.Tests.Surveys;

public class GetSurveyByIdQueryValidatorTests
{
    private readonly GetSurveyByIdQueryValidator _validator = new();

    [Fact]
    public void Validate_WhenSurveyIdIsValid_ShouldPass()
    {
        var query = new GetSurveyByIdQuery(Guid.NewGuid());

        var result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WhenSurveyIdIsEmpty_ShouldFail()
    {
        var query = new GetSurveyByIdQuery(Guid.Empty);

        var result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            error => error.PropertyName == nameof(query.SurveyId)
                && error.ErrorMessage == "O identificador do levantamento é obrigatório.");
    }
}
