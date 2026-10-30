using AcudeMonitor.Domain.Exceptions;
using AcudeMonitor.Domain.ValueObjects;

namespace AcudeMonitor.Domain.Entities;

public class Reservoir
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public IReadOnlyList<Coordinate> Outline { get; private set; } = null!;
    public string? Notes { get; private set; }
    private Reservoir() { }
    public Reservoir(string name, IReadOnlyList<Coordinate> outline, string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(
                "O nome do reservatório é obrigatório.");

        if (outline is null)
            throw new DomainException(
                "O contorno do reservatório é obrigatório.");

        var points = outline.ToList();

        if (points.Count < 3)
            throw new DomainException(
                "O contorno do reservatório deve possuir pelo menos três pontos.");

        if (points.Any(point => point is null))
            throw new DomainException(
                "O contorno do reservatório não pode conter pontos nulos.");

        Id = Guid.NewGuid();
        Name = name.Trim();
        Outline = Array.AsReadOnly(outline.ToArray());
        Notes = notes;
    }
}
