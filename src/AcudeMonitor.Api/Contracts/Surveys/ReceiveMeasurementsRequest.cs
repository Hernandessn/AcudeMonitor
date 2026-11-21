using System.ComponentModel.DataAnnotations;

namespace AcudeMonitor.Api.Contracts.Surveys;

public sealed class ReceiveMeasurementsRequest : IValidatableObject
{
    public IReadOnlyList<MeasurementRequest> Measurements { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Measurements is null)
        {
            yield return new ValidationResult(
                "A lista de medições é obrigatória.",
                [nameof(Measurements)]);

            yield break;
        }

        for (var i = 0; i < Measurements.Count; i++)
        {
            if (Measurements[i] is null)
            {
                yield return new ValidationResult(
                    $"O elemento na posição {i} não pode ser nulo.",
                    [$"{nameof(Measurements)}[{i}]"]);
            }
        }
    }
}