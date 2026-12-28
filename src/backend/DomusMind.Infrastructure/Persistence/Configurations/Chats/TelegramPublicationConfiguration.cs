using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Chats;

public sealed class TelegramPublicationJobConfiguration : IEntityTypeConfiguration<TelegramPublicationJobRecord>
{
    public void Configure(EntityTypeBuilder<TelegramPublicationJobRecord> b)
    {
        b.ToTable("telegram_publication_jobs"); b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.FamilyId).HasColumnName("family_id");
        b.Property(x => x.PairingId).HasColumnName("pairing_id");
        b.Property(x => x.GrantId).HasColumnName("grant_id");
        b.Property(x => x.IsSharedAgendaSchedule).HasColumnName("is_shared_agenda_schedule");
        b.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
        b.Property(x => x.AuthorizedByUserId).HasColumnName("authorized_by_user_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(80);
        b.Property(x => x.Producer).HasColumnName("producer").HasMaxLength(40);
        b.Property(x => x.ResourceIdsJson).HasColumnName("resource_ids_json");
        b.Property(x => x.TimeZoneId).HasColumnName("time_zone_id").HasMaxLength(128);
        b.Property(x => x.AtLocal).HasColumnName("at_local");
        b.Property(x => x.QuietStart).HasColumnName("quiet_start");
        b.Property(x => x.QuietEnd).HasColumnName("quiet_end");
        b.Property(x => x.State).HasColumnName("state").HasMaxLength(24);
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(64);
        b.Property(x => x.Revision).HasColumnName("revision").IsConcurrencyToken();
        b.Property(x => x.EnabledRevision).HasColumnName("enabled_revision");
        b.Property(x => x.PairingGeneration).HasColumnName("pairing_generation");
        b.Property(x => x.GrantRevision).HasColumnName("grant_revision");
        b.Property(x => x.DisclosedRouteRevision).HasColumnName("disclosed_route_revision").HasMaxLength(128);
        b.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
        b.Property(x => x.EnabledAtUtc).HasColumnName("enabled_at_utc");
        b.Property(x => x.RevokedAtUtc).HasColumnName("revoked_at_utc");
        b.Property(x => x.LastScanAtUtc).HasColumnName("last_scan_at_utc");
        b.Property(x => x.LocalDateFence).HasColumnName("local_date_fence");
        b.Property(x => x.ActiveExecutionId).HasColumnName("active_execution_id");
        b.Property(x => x.LastExecutionId).HasColumnName("last_execution_id");
        b.HasIndex(x => new { x.State, x.FamilyId });
        b.HasIndex(x => x.PairingId).IsUnique().HasFilter("is_shared_agenda_schedule");
        // Scoped references are validated by commands/policies; revoked control retention is independent.
    }
}
