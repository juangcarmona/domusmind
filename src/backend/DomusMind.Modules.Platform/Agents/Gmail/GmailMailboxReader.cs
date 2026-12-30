using System.Text.Json;

namespace DomusMind.Modules.Platform.Agents.Gmail;

/// <summary>Combines results from mailboxes already authorized for the current personal request.</summary>
internal sealed class GmailMailboxReader(GmailReadClient gmail)
{
    internal async Task<IReadOnlyList<GmailMailboxSearchResult>> SearchAsync(
        IReadOnlyList<AuthorizedGmailMailbox> mailboxes, string query, CancellationToken ct)
    {
        var results = new List<GmailMailboxSearchResult>(mailboxes.Count);
        foreach (var mailbox in mailboxes)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(mailbox.AccessToken))
            {
                results.Add(new(mailbox.ConnectionId, mailbox.Address, [], GmailMailboxCoverage.Unavailable));
                continue;
            }

            try
            {
                // A page is sufficient for review and may be incomplete. Never use the
                // provider's thread count or messageCount as a count of matching messages.
                var page = await gmail.SearchAsync(mailbox.AccessToken, query, null, ct);
                results.Add(new(mailbox.ConnectionId, mailbox.Address, page.Threads ?? [],
                    page.IsPartial ? GmailMailboxCoverage.Partial : GmailMailboxCoverage.Available));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException)
            {
                results.Add(new(mailbox.ConnectionId, mailbox.Address, [], GmailMailboxCoverage.Unavailable));
            }
        }

        return results;
    }
}

internal enum GmailMailboxCoverage
{
    Available,
    Partial,
    Unavailable,
}

internal sealed class AuthorizedGmailMailbox(Guid connectionId, string address, string? accessToken)
{
    internal Guid ConnectionId { get; } = connectionId;
    internal string Address { get; } = address;
    internal string? AccessToken { get; } = accessToken;
}

internal sealed record GmailMailboxSearchResult(Guid ConnectionId, string Address,
    IReadOnlyList<GmailThread> Threads, GmailMailboxCoverage Coverage);
