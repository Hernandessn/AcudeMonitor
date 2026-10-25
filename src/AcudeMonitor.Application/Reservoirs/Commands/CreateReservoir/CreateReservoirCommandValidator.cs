
using FluentValidation;

namespace AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;

public class CreateReservoirCommandValidator : AbstractValidator<CreateReservoirCommand>
{
    public CreateReservoirCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Outline)
            .NotNull()
            .NotEmpty()
            .Must(outline => outline is not null && outline.Count >= 3)
            .WithMessage("O contorno deve ter pelo menos três pontos.");

        RuleForEach(x => x.Outline)
            .ChildRules(point =>
            {
                point.RuleFor(x => x.Latitude)
                    .InclusiveBetween(-90, 90)
                    .WithMessage("A latitude deve estar entre -90 e 90.");

                point.RuleFor(x => x.Longitude)
                    .InclusiveBetween(-180, 180)
                    .WithMessage("A longitude deve estar entre -180 e 180.");
            })
            .When(x => x.Outline is not null);
    }

}

