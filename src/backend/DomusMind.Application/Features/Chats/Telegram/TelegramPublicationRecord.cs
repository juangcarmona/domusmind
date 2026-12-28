namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramPublicationJobRecord
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid PairingId { get; set; }
    public Guid GrantId { get; set; }
    public bool IsSharedAgendaSchedule { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? AuthorizedByUserId { get; set; }
    public string Name { get; set; } = "";
    public string Producer { get; set; } = "DailyAgenda";
    public string ResourceIdsJson { get; set; } = "[]";
    public string TimeZoneId { get; set; } = "";
    public TimeOnly AtLocal { get; set; }
    public TimeOnly QuietStart { get; set; } = new(22, 0);
    public TimeOnly QuietEnd { get; set; } = new(8, 0);
    public string State { get; set; } = "Disabled";
    public string? Reason { get; set; }
    public long Revision { get; set; } = 1;
    public long? EnabledRevision { get; set; }
    public long PairingGeneration { get; set; }
    public long GrantRevision { get; set; }
    public string DisclosedRouteRevision { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? EnabledAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public DateTime? LastScanAtUtc { get; set; }
    public DateOnly? LocalDateFence { get; set; }
    public Guid? ActiveExecutionId { get; set; }
    public Guid? LastExecutionId { get; set; }
}
