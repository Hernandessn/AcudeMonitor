using FluentValidation;

namespace AcudeMonitor.Application.Surveys.Commands.StartSurvey;

public class StartSurveyCommandValidator
    : AbstractValidator<StartSurveyCommand>
{
    public StartSurveyCommandValidator()
    {
        RuleFor(x => x.ReservoirId)
            .NotEmpty()
            .WithMessage("O reservatório é obrigatório.");

        RuleFor(x => x.StartedAt)
            .NotEmpty()
            .WithMessage("A data e hora de início são obrigatórias.");

        RuleFor(x => x.Equipment)
            .MaximumLength(100)
            .WithMessage("O equipamento deve ter no máximo 100 caracteres.");

        RuleFor(x => x.Observations)
            .MaximumLength(1000)
            .WithMessage("As observações devem ter no máximo 1.000 caracteres.");
    }
}