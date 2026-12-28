using System.Text.RegularExpressions;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramShoppingRequest(string? Item, string? List, string? Code, bool Cancel = false)
{
    public static bool IsDecision(string text, string username) =>
        Regex.IsMatch(text, @"\b(?:confirma|cancela)\s+compra\s+[A-F0-9]{16}\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
        || Regex.IsMatch(text, @"@" + Regex.Escape(username) + @"\s+(?:confirma|cancela)\s+compra\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static TelegramShoppingRequest? Parse(string text, string username)
    {
        var prefix = "@" + username + " ";
        if (text.Length > 420 || !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            || text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029'))
            return null;

        var command = text[prefix.Length..].Trim();
        var decision = Regex.Match(command, @"\A(confirma|cancela) compra ([0-9a-f]{16})\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (decision.Success)
            return new(null, null, decision.Groups[2].Value.ToUpperInvariant(),
                decision.Groups[1].Value.Equals("cancela", StringComparison.OrdinalIgnoreCase));

        var proposal = Regex.Match(command, """\A(?:añade|anade) ([^"]+?)(?: a (?:(?:la lista )?"([^"]+)"|la compra))?\z""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!proposal.Success) return null;
        var item = proposal.Groups[1].Value.Trim();
        if (item.Length is 0 or > ListLimits.ItemNameMaxLength
            || Regex.IsMatch(item, @"[,;+/]|\b(?:y|e|o|u|en la lista|a la lista|también|luego)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return null;
        return new(item, proposal.Groups[2].Success ? proposal.Groups[2].Value.Trim() : null, null);
    }
}

public sealed record TelegramShoppingEvidence(Guid ListId, string? DisplayName, DateTime? OfferExpiresAtUtc = null,
    bool RequiresListsRead = false, IReadOnlyList<Guid>? ItemIds = null, bool Purchased = false);
public sealed record TelegramAgendaActionEvidence(Guid PlanId, DateOnly Date, TimeOnly Time, string Title);

public interface ITelegramShoppingActions
{
    Task<bool> IsOwlShoppingResultAsync(Guid origin, CancellationToken ct);
    Task<bool> IsRecentShoppingResultAsync(Guid origin, CancellationToken ct);
    Task<bool> IsLiveFamilyPromptAsync(Guid origin, CancellationToken ct);
    Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord execution, string original, CancellationToken ct);
    Task<bool> IsEvidenceCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<TelegramShoppingEvidence>? evidence, CancellationToken ct);
    Task<bool> IsAgendaEvidenceCurrentAsync(TelegramExecutionRecord execution, TelegramAgendaActionEvidence? evidence, CancellationToken ct);
}
