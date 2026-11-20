using FluentValidation;

namespace AcudeMonitor.Application.Surveys.Commands.CompleteSurvey;

public class CompleteSurveyCommandValidator
    : AbstractValidator<CompleteSurveyCommand>
{
    private static readonly TimeSpan FutureTolerance =
        TimeSpan.FromMinutes(5);

    public CompleteSurveyCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.SurveyId)
            .NotEmpty();

        RuleFor(x => x.CompletedAt)
            .NotEmpty()
            .Must(completedAt =>
                completedAt <= timeProvider.GetUtcNow().Add(FutureTolerance))
            .WithMessage(
                "A data e hora de conclusão não podem ultrapassar o horário atual em mais de 5 minutos.");
    }
}