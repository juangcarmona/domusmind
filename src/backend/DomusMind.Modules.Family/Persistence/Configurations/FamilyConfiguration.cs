using FamilyAggregate = DomusMind.Domain.Family.Family;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Family.Persistence.Configurations;

internal sealed class FamilyConfiguration : IEntityTypeConfiguration<FamilyAggregate>
{
    public void Configure(EntityTypeBuilder<FamilyAggregate> builder)
    {
        builder.ToTable("families");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id)
            .HasConversion(
                id => id.Value,
                value => FamilyId.From(value))
            .HasColumnName("id")
            .IsRequired();

        builder.Property(f => f.Name)
            .HasConversion(
                name => name.Value,
                value => FamilyName.Create(value))
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(f => f.PrimaryLanguageCode)
            .HasColumnName("primary_language_code")
            .HasMaxLength(10);

        builder.Property(f => f.FirstDayOfWeek)
            .HasColumnName("first_day_of_week")
            .HasMaxLength(10);

        builder.Property(f => f.DateFormatPreference)
            .HasColumnName("date_format_preference")
            .HasMaxLength(20);

        builder.Property(f => f.TimeZoneId)
            .HasColumnName("time_zone_id")
            .HasMaxLength(100);

        builder.Property(f => f.IconPng).HasColumnName("icon_png").HasMaxLength(131_072);

        // The default gives the usual quiet hours to the households that exist already.
        builder.Property(f => f.QuietHoursStart).HasColumnName("quiet_hours_start").HasDefaultValue(new TimeOnly(22, 0));
        builder.Property(f => f.QuietHoursEnd).HasColumnName("quiet_hours_end").HasDefaultValue(new TimeOnly(8, 0));

        builder.Property(f => f.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.HasMany(f => f.Members)
            .WithOne()
            .HasForeignKey("FamilyId")
            .IsRequired();

        builder.Navigation(f => f.Members)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(f => f.DomainEvents);
    }
}
