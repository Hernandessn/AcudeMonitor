using FluentValidation;

namespace AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

public class CompleteSurveyCommandValidator : AbstractValidator<CompleteSurveyCommand>
{
    public CompleteSurveyCommandValidator()
    {
        RuleFor(x => x.SurveyId).NotEmpty();
        RuleFor(x => x.CompletedAt).NotEmpty();
    }
}
