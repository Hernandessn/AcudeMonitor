using AcudeMonitor.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace AcudeMonitor.Infrastructure.Persistence.Converters;

public class CoordinateListConverter
    : ValueConverter<IReadOnlyList<Coordinate>, string>
{
    public CoordinateListConverter()
        : base(
            value => JsonSerializer.Serialize(
                value,
                (JsonSerializerOptions?)null
            ),

            json => Array.AsReadOnly(
                JsonSerializer.Deserialize<Coordinate[]>(
                    json,
                    (JsonSerializerOptions?)null
                )!
            )
        )
    {
    }
}
