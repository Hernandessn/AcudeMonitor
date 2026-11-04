using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AcudeMonitor.Infrastructure.Persistence.Converters;

public class DateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTime>
{
    public DateTimeOffsetConverter() : base(
        value => value.UtcDateTime,
        value => new DateTimeOffset(
            DateTime.SpecifyKind(value, DateTimeKind.Utc)
        )
    )
    {
        
    }
}
