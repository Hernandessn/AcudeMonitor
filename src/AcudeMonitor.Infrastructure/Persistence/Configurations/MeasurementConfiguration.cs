using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Domain.ValueObjects;
using AcudeMonitor.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace AcudeMonitor.Infrastructure.Persistence.Configurations;

public class MeasurementConfiguration : IEntityTypeConfiguration<Measurement>
{
    public void Configure(EntityTypeBuilder<Measurement> builder)
    {
        builder.ToTable("Measurements");

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property<Guid>("SurveyId");

        builder.HasKey("SurveyId", nameof(Measurement.Id));

        builder.HasIndex("SurveyId", nameof(Measurement.MeasuredAt), nameof(Measurement.Id))
               .HasDatabaseName("IX_Measurements_SurveyId_MeasuredAt_Id");

        builder.Property(m => m.Depth)
            .HasConversion(
                depth => depth.Meters,
                value => new Depth(value)
            )
            .IsRequired();

        builder.Property(m => m.Position)
            .HasColumnType("json")
            .HasConversion(
                position => JsonSerializer.Serialize(
                    position,
                    (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<Coordinate>(
                    json,
                    (JsonSerializerOptions?)null)!
            )
            .IsRequired();

        builder.Property(m => m.MeasuredAt)
            .HasConversion<DateTimeOffsetConverter>()
            .HasColumnType("datetime(6)")
            .IsRequired();

        builder.Property(r => r.TemperatureC)
            .IsRequired(false);

        builder.Property(r => r.TurbidityNtu)
            .IsRequired(false);

        builder.Property(r => r.IsSuspect)
            .IsRequired();

        builder.HasOne<Survey>()
            .WithMany(s => s.Measurements)
            .HasForeignKey("SurveyId")
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
