using System.Text.Json;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramReadScope(IReadOnlyList<string> Capabilities, bool AllSharedResources,
    IReadOnlyList<Guid> ResourceIds, TimeZoneInfo TimeZone)
{
    public static readonly string[] SupportedCapabilities = ["Agenda", "Tasks", "Lists", "Areas"];
    public bool Allows(string capability) => Capabilities.Contains(capability, StringComparer.Ordinal);
    public static TelegramReadScope? Parse(TelegramReadGrantRecord grant)
    {
        try
        {
            var capabilities = JsonSerializer.Deserialize<string[]>(grant.CapabilitiesJson) ?? [];
            var resources = JsonSerializer.Deserialize<string[]>(grant.ResourceIdsJson) ?? [];
            var all = resources.Length == 1 && resources[0] == "*";
            if (capabilities.Length is < 1 or > 4 || capabilities.Distinct().Count() != capabilities.Length
                || capabilities.Any(x => !SupportedCapabilities.Contains(x) && !(x == "Assets" && grant.ExpiresAtUtc is null)) || resources.Length is < 1 or > 100
                || !TimeZoneInfo.TryFindSystemTimeZoneById(grant.ReadTimeZone, out var zone) || !zone.HasIanaId) return null;
            if (grant.ExpiresAtUtc is null && (grant.DisclosedHerdRevision is not null || !all
                || !TelegramSharedAgenda.IsHouseholdReadScope(capabilities)
                    && (grant.AllowInference || !capabilities.SequenceEqual(["Agenda"]))))
                return null;
            if (all) return new(capabilities, true, [], zone);
            var ids = resources.Select(x => Guid.TryParse(x, out var id) ? id : Guid.Empty).ToArray();
            return ids.Any(x => x == Guid.Empty) || ids.Distinct().Count() != ids.Length ? null : new(capabilities, false, ids, zone);
        }
        catch (JsonException) { return null; }
    }
}
