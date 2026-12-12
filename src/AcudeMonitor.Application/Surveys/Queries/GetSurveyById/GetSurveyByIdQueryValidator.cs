using FluentValidation;

namespace AcudeMonitor.Application.Surveys.Queries.GetSurveyById;

public sealed class GetSurveyByIdQueryValidator : AbstractValidator<GetSurveyByIdQuery>
{
    public GetSurveyByIdQueryValidator()
    {
        RuleFor(query => query.SurveyId)
            .NotEmpty()
            .WithMessage("O identificador do levantamento é obrigatório.");
    }
}
