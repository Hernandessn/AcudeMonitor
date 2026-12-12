using FluentValidation;

namespace AcudeMonitor.Application.Reservoirs.Queries.GetReservoir;
public sealed class GetReservoirQueryValidator
    : AbstractValidator<GetReservoirQuery>
{
    public GetReservoirQueryValidator()
    {
        RuleFor(query => query.ReservoirId)
            .NotEmpty()
            .WithMessage("O identificador do reservatório é obrigatório.");
    }
}