using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Removals.Contracts;

namespace DomusMind.Modules.Documents;

/// <summary>
/// Writes the member-scoped records of the removal ledger (ADR-0027 amendment 1) for a change of audience. The command writes the
/// ledger first and commits its own change afterwards (decision 3): if the commit fails, an extra restriction only keeps a member
/// out. A record names the document and the member (or the Telegram search audience) and never any content or grant.
/// </summary>
internal sealed class DocumentRestrictions(IRemovalLedger ledger, DocumentRemovalState state)
{
    /// <summary>
    /// Records <c>restricted</c> for every member in <paramref name="removed"/> that is not denied yet, and <c>lifted</c> for every
    /// member of <paramref name="audience"/> that is denied now. The new records also take effect in this process at once.
    /// </summary>
    public async Task RecordAudienceChangeAsync(Guid documentId, IReadOnlyCollection<Guid> removed, IReadOnlyCollection<Guid> audience, CancellationToken ct)
    {
        var written = new List<RemovalRecord>();
        try
        {
            var denied = NetDenied(await ledger.ReadSourceAsync(DocumentRemovalState.SourceKind, documentId.ToString("D"), ct));
            foreach (var member in removed.Where(member => !denied.Contains(member.ToString("D"))))
                written.Add(await WriteAsync(documentId, member.ToString("D"), RemovalReasons.Restricted, ct));
            foreach (var member in audience.Except(removed).Where(member => denied.Contains(member.ToString("D"))))
                written.Add(await WriteAsync(documentId, member.ToString("D"), RemovalReasons.Lifted, ct));
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            throw new DocumentException(503, "document_removal_ledger_unavailable");
        }
        finally
        {
            state.ApplyMemberRecords(written);
        }
    }

    /// <summary>Records <c>revoked</c> for the Telegram group-search audience of a document, once.</summary>
    public async Task RecordSearchRevocationAsync(Guid documentId, CancellationToken ct)
    {
        var written = new List<RemovalRecord>();
        try
        {
            var denied = NetDenied(await ledger.ReadSourceAsync(DocumentRemovalState.SourceKind, documentId.ToString("D"), ct));
            if (!denied.Contains(RemovalSubjects.TelegramSearch))
                written.Add(await WriteAsync(documentId, RemovalSubjects.TelegramSearch, RemovalReasons.Revoked, ct));
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            throw new DocumentException(503, "document_removal_ledger_unavailable");
        }
        finally
        {
            state.ApplyMemberRecords(written);
        }
    }

    private Task<RemovalRecord> WriteAsync(Guid documentId, string subject, string reason, CancellationToken ct) =>
        ledger.RecordAsync(new NewRemoval(DocumentRemovalState.SourceKind, documentId.ToString("D"), reason, Retired: false, subject), ct);

    /// <summary>The subjects whose latest restriction is newer than their latest lift, replaying the records in ledger order.</summary>
    private static HashSet<string> NetDenied(IReadOnlyList<RemovalRecord> records)
    {
        var denied = new HashSet<string>();
        foreach (var record in records.Where(r => r.MemberId is not null).OrderBy(r => r.Sequence))
        {
            var subject = Guid.TryParse(record.MemberId, out var member) ? member.ToString("D") : record.MemberId!;
            if (record.ReasonKind == RemovalReasons.Lifted) denied.Remove(subject);
            else denied.Add(subject);
        }

        return denied;
    }
}
