using System.Text.Json;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>What a verified group may read: whole kinds of what the household shares, never single records.</summary>
public sealed record TelegramReadScope(IReadOnlyList<string> Capabilities, TimeZoneInfo TimeZone)
{
    /// <summary>What a household shares with its verified group, under one consent.</summary>
    public static readonly string[] HouseholdCapabilities = ["Agenda", "Tasks", "Lists", "Areas", "Assets"];
    public bool Allows(string capability) => Capabilities.Contains(capability, StringComparer.Ordinal);
    public static TelegramReadScope? Parse(TelegramReadGrantRecord grant)
    {
        try
        {
            var capabilities = JsonSerializer.Deserialize<string[]>(grant.CapabilitiesJson) ?? [];
            return capabilities.Length > 0 && capabilities.Distinct().Count() == capabilities.Length && capabilities.All(HouseholdCapabilities.Contains)
                && TelegramPublicationTiming.TryZone(grant.ReadTimeZone, out var zone) ? new(capabilities, zone!) : null;
        }
        catch (JsonException) { return null; }
    }
}
