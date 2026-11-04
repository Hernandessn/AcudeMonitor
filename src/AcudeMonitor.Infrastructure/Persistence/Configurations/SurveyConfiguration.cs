using AcudeMonitor.Domain.Entities;
using AcudeMonitor.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcudeMonitor.Infrastructure.Persistence.Configurations;

public class SurveyConfiguration : IEntityTypeConfiguration<Survey>
{
    public void Configure(EntityTypeBuilder<Survey> builder)
    {
        builder.HasKey(r => r.Id);

        builder.HasOne<Reservoir>()
            .WithMany()
            .HasForeignKey(r => r.ReservoirId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Navigation(r => r.Measurements)
            .HasField("_measurements")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(r => r.StartedAt)
            .HasConversion<DateTimeOffsetConverter>()
            .HasColumnType("datetime(6)")
            .IsRequired();

        builder.Property(r => r.CompletedAt)
            .HasConversion<DateTimeOffsetConverter>()
            .HasColumnType("datetime(6)")
            .IsRequired(false);
    }
}
