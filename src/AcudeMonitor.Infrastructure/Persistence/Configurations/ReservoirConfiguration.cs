using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcudeMonitor.Infrastructure.Persistence.Configurations;

public class ReservoirConfiguration : IEntityTypeConfiguration<Reservoir>
{
    public void Configure(EntityTypeBuilder<Reservoir> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(r => r.Notes)
            .IsRequired(false);

        var outline = builder.Property(r => r.Outline)
            .HasColumnType("json")
            .HasConversion<CoordinateListConverter>()
            .IsRequired();

        outline.Metadata.SetValueComparer(
            new ValueComparer<IReadOnlyList<Coordinate>>(
                (left, right) => AreEqual(left, right),
                value => GetOutlineHashCode(value),
                value => CreateSnapshot(value)
            )
        );
    }

    private static bool AreEqual(
        IReadOnlyList<Coordinate>? left,
        IReadOnlyList<Coordinate>? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        return left.SequenceEqual(right);
    }

    private static int GetOutlineHashCode(
        IReadOnlyList<Coordinate> value)
    {
        var hashCode = new HashCode();

        foreach (var coordinate in value)
            hashCode.Add(coordinate);

        return hashCode.ToHashCode();
    }

    private static IReadOnlyList<Coordinate> CreateSnapshot(
        IReadOnlyList<Coordinate> value)
    {
        return Array.AsReadOnly(value.ToArray());
    }
}
