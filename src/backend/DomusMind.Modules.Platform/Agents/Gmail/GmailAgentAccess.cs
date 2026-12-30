using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed class GmailAgentAccess(GmailMailboxOwnership ownership, GmailOAuthClient oauth,
    IAgentAuthority authority, IDataProtectionProvider protection)
{
    private readonly IDataProtector _tokens = protection.CreateProtector(GmailMailboxConsent.RefreshPurpose);

    internal async Task<GmailOwner?> OwnerAsync(AgentPrincipal agent, string tool, CancellationToken ct)
    {
        if (agent.Kind != PersonalAgentWork.Kind || !agent.MayUse(tool) ||
            !await IsCurrentAsync(agent, tool, ct))
            return null;

        return await ownership.FindAdultAsync(agent.MemberId, ct);
    }

    internal Task<GmailMailbox[]> MailboxesAsync(GmailOwner owner, Guid? connectionId, CancellationToken ct) =>
        ownership.Mailboxes(owner).AsNoTracking()
            .Where(mailbox => connectionId == null || mailbox.Id == connectionId)
            .OrderBy(mailbox => mailbox.Address).ToArrayAsync(ct);

    internal async Task<string?> TokenAsync(GmailOwner owner, GmailMailbox mailbox, CancellationToken ct)
    {
        if (!await IsCurrentAsync(owner, mailbox, ct)) return null;
        try
        {
            var access = await oauth.RefreshAsync(_tokens.Unprotect(mailbox.ProtectedRefreshToken), ct);
            return access is not null && await IsCurrentAsync(owner, mailbox, ct) ? access : null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or CryptographicException)
        {
            return null;
        }
    }

    internal async Task<bool> IsCurrentAsync(AgentPrincipal agent, string tool, CancellationToken ct) =>
        (await authority.DeriveAsync(new WorkTokenSubject(agent.ItemId, agent.Generation), ct)).Principal is { } current
        && current.Kind == PersonalAgentWork.Kind && current.Agent == agent.Agent && current.MemberId == agent.MemberId
        && current.MayUse(tool);

    internal Task<bool> IsCurrentAsync(GmailOwner owner, GmailMailbox mailbox, CancellationToken ct) =>
        ownership.Mailboxes(owner).AnyAsync(row => row.Id == mailbox.Id && row.Revision == mailbox.Revision, ct);

    internal static GmailThreadEvidence Project(GmailThread thread, bool includeBody)
    {
        var messages = thread.Messages ?? [];
        var limit = includeBody ? 20 : 5;
        return new GmailThreadEvidence(thread.Id, thread.ViewUrl, messages.TakeLast(limit).Select(message =>
            new GmailMessageEvidence(Clip(message.Sender, 256), Clip(message.Subject, 300),
                Clip(includeBody ? message.PlaintextBody : message.Snippet, includeBody ? 3000 : 300),
                message.Date, message.ViewUrl, (message.LabelIds ?? []).Take(20).ToArray())).ToArray(),
            messages.Count > limit || thread.MessageCount > messages.Count ||
            (includeBody && messages.Any(message => message.PlaintextBody?.Length > 3000)));
    }

    private static string? Clip(string? value, int limit) => value is { } text && text.Length > limit ? text[..limit] : value;
}
