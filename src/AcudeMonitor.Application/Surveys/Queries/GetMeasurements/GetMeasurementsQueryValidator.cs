using AcudeMonitor.Application.Common.Pagination;
using FluentValidation;

namespace AcudeMonitor.Application.Surveys.Queries.GetMeasurements;

public sealed class GetMeasurementsQueryValidator
    : AbstractValidator<GetMeasurementsQuery>
{
    public GetMeasurementsQueryValidator()
    {
        RuleFor(query => query.SurveyId)
            .NotEmpty()
            .WithMessage("O identificador do levantamento é obrigatório.");

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, 1000)
            .WithMessage("O tamanho da página deve estar entre 1 e 1000.");

        RuleFor(query => query.Cursor)
            .Must(BeValidCursor)
            .When(query => !string.IsNullOrEmpty(query.Cursor))
            .WithMessage("O cursor informado é inválido.");
    }

    private static bool BeValidCursor(string? cursor)
    {
        try
        {
            MeasurementCursorCodec.Decode(cursor!);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}