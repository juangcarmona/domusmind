using System.Text.Json;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Tasks;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class RoutineConfiguration : IEntityTypeConfiguration<Routine>
{
    public void Configure(EntityTypeBuilder<Routine> builder)
    {
        builder.Property(entry => entry.CreatedByMemberId).HasColumnName("created_by_member_id");
        builder.ToTable("routines");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasConversion(id => id.Value, value => RoutineId.From(value))
            .HasColumnName("id")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(r => r.FamilyId)
            .HasConversion(id => id.Value, value => FamilyId.From(value))
            .HasColumnName("family_id")
            .IsRequired();

        builder.OwnsOne(r => r.Name, name =>
        {
            name.Property(n => n.Value)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();
        });

        builder.Property(r => r.Scope)
            .HasConversion<string>()
            .HasColumnName("scope")
            .HasMaxLength(20)
            .IsRequired();

        builder.OwnsOne(r => r.Color, color =>
        {
            color.Property(c => c.Value)
                .HasColumnName("color")
                .HasMaxLength(7)
                .IsRequired();
        });

        builder.OwnsOne(r => r.Schedule, schedule =>
        {
            schedule.Property(s => s.Frequency)
                .HasConversion<string>()
                .HasColumnName("schedule_frequency")
                .HasMaxLength(20)
                .IsRequired();

            schedule.Property(s => s.MonthOfYear)
                .HasColumnName("schedule_month_of_year");

            schedule.Property(s => s.LastDayOfMonth)
                .HasColumnName("schedule_last_day_of_month");

            schedule.Property(s => s.Time)
                .HasColumnName("schedule_time");

            schedule.Property(s => s.EndTime)
                .HasColumnName("schedule_end_time");

            schedule.Property(s => s.EndDate)
                .HasColumnName("schedule_end_date");

            schedule.Property(s => s.Reminder)
                .HasConversion(value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<RoutineReminder>(json, (JsonSerializerOptions?)null))
                .HasColumnName("schedule_reminder")
                .HasColumnType("jsonb");

            var daysOfWeek = schedule.Property(s => s.DaysOfWeek)
                .HasConversion(
                    v => string.Join(",", v.Select(x => (int)x)),
                    v => string.IsNullOrWhiteSpace(v)
                        ? Array.Empty<DayOfWeek>()
                        : v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(x => (DayOfWeek)int.Parse(x))
                            .ToArray())
                .HasColumnName("schedule_days_of_week")
                .HasColumnType("text")
                .IsRequired();
            daysOfWeek.Metadata.SetValueComparer(new ValueComparer<IReadOnlyCollection<DayOfWeek>>(
                (current, snapshot) => current!.SequenceEqual(snapshot!),
                value => value!.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
                value => value!.ToArray()));

            var daysOfMonth = schedule.Property(s => s.DaysOfMonth)
                .HasConversion(
                    v => string.Join(",", v),
                    v => string.IsNullOrWhiteSpace(v)
                        ? Array.Empty<int>()
                        : v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .Select(int.Parse)
                            .ToArray())
                .HasColumnName("schedule_days_of_month")
                .HasColumnType("text")
                .IsRequired();
            daysOfMonth.Metadata.SetValueComparer(new ValueComparer<IReadOnlyCollection<int>>(
                (current, snapshot) => current!.SequenceEqual(snapshot!),
                value => value!.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
                value => value!.ToArray()));
        });

        builder.OwnsMany<RoutineTargetMember>("_targetMembers", members =>
        {
            members.ToTable("routine_target_members");

            members.WithOwner()
                .HasForeignKey("routine_id");

            members.Property<RoutineId>("routine_id")
                .HasConversion(id => id.Value, value => RoutineId.From(value))
                .HasColumnName("routine_id")
                .IsRequired();

            members.Property(x => x.Id)
                .HasConversion(id => id.Value, value => MemberId.From(value))
                .HasColumnName("member_id")
                .IsRequired();

            members.Ignore(x => x.MemberId);

            members.HasKey("routine_id", "Id");

            members.HasIndex("Id");
            members.HasIndex("routine_id", "Id").IsUnique();
        });

        builder.Navigation("_targetMembers")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(r => r.ShownFrom)
            .HasColumnName("shown_from")
            .IsRequired();

        builder.Property(r => r.PausedUntil)
            .HasColumnName("paused_until");

        builder.Property(r => r.PastPeriods)
            .HasConversion(periods => RoutinePeriodJson.Write(periods), json => RoutinePeriodJson.Read(json),
                new ValueComparer<IReadOnlyList<RoutinePeriod>>(
                    (current, snapshot) => ReferenceEquals(current, snapshot),
                    periods => periods.Count,
                    periods => periods))
            .HasColumnName("past_periods")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(r => r.Exceptions)
            .HasConversion(items => JsonSerializer.Serialize(items, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<RoutineException[]>(json, (JsonSerializerOptions?)null)!,
                new ValueComparer<IReadOnlyList<RoutineException>>(
                    (current, snapshot) => current!.SequenceEqual(snapshot!),
                    items => items.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
                    items => items.ToArray()))
            .HasColumnName("occurrence_exceptions")
            .HasColumnType("jsonb")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Ignore(r => r.TargetMemberIds);
        builder.Ignore(r => r.DomainEvents);

        builder.Property(r => r.AreaId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? ResponsibilityDomainId.From(value.Value) : (ResponsibilityDomainId?)null)
            .HasColumnName("area_id");

        builder.HasIndex(r => r.FamilyId);
        builder.HasIndex(r => new { r.FamilyId, r.Status });
    }
}
