namespace DomusMind.Agents.Contracts;

public static class GmailTools
{
    public const string Search = "search_gmail";
    public const string Read = "read_gmail_thread";
    public const string AgentType = "mail";
}

public sealed record GmailSearchRequest(string? Query, Guid? ConnectionId, string? PageToken);
public sealed record GmailReadRequest(Guid ConnectionId, string? ThreadId);
public sealed record GmailSearchResponse(IReadOnlyList<GmailMailboxSearch> Mailboxes);
public sealed record GmailMailboxSearch(Guid ConnectionId, string Address, string Coverage,
    string? NextPageToken, IReadOnlyList<GmailThreadEvidence> Threads);
public sealed record GmailThreadEvidence(string ThreadId, string? Url, IReadOnlyList<GmailMessageEvidence> Messages,
    bool Partial);
public sealed record GmailMessageEvidence(string? Sender, string? Subject, string? Text, DateTimeOffset? Date, string? Url,
    IReadOnlyList<string> Labels);
