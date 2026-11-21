using System.ComponentModel.DataAnnotations;

namespace AcudeMonitor.Api.Contracts.Reservoirs;

public sealed class CreateReservoirRequest : IValidatableObject
{
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "O contorno do reservatório é obrigatório.")]
    public IReadOnlyList<CoordinateRequest?>? Outline { get; set; } = [];

    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Outline is null)
            yield break;

        for (var i = 0; i < Outline.Count; i++)
        {
            if (Outline[i] is null)
            {
                yield return new ValidationResult(
                    $"O ponto na posição {i} não pode ser nulo.",
                    [$"{nameof(Outline)}[{i}]"]);
            }
        }
    }
}