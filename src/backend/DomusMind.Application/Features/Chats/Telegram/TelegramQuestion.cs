namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramQuestion(string? Capability, DateOnly From, DateOnly To, bool IsAction,
    bool NeedsInference, string? Clarification, bool HasExplicitPeriod = false, bool PendingShopping = false,
    bool RequestsHerd = false, bool ListCatalog = false, bool PropertiesOnly = false,
    TelegramPersonalCalendars PersonalCalendars = TelegramPersonalCalendars.None);

/// <summary>What an Agenda answer says about the connected calendars of the members (BR-CALENDAR-SHARED-EXTERNAL-ENTRIES).</summary>
public enum TelegramPersonalCalendars
{
    /// <summary>Nothing. A scheduled publication does not include them.</summary>
    None,

    /// <summary>Only the time in which each member is busy.</summary>
    BusyTime,

    /// <summary>The requester asked about their own day: their entries as the household sees them, and nobody else's.</summary>
    Requester,
}
