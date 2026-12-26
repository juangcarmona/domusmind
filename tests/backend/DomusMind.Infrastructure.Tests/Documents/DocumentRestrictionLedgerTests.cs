using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Documents;

// Restrictions and revocations in the removal ledger (ADR-0027 amendment 1): an older restored volume or database cannot bring back
// a wider audience, and a lift never reopens a deleted document.
public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task ARestrictionSurvivesTheRestoreOfAnOlderSnapshot()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        Assert.True(await CanRead(p, shared));
        var monday = BackUpVolume(p);

        var removed = await p.SetReaders(shared, [], default);
        Assert.False(await CanRead(p, removed));
        var record = Assert.Single(p.Ledger.Records);
        Assert.Equal(RemovalReasons.Restricted, record.ReasonKind);
        Assert.Equal(shared.Id.ToString("D"), record.SourceId);
        Assert.Equal(p.ReaderMember.ToString("D"), record.MemberId);
        Assert.False(record.Retired);

        // Wednesday: Monday's volume and Monday's audience come back. Only the ledger was not restored.
        RestoreVolume(p, monday);
        await RestoreAudience(p, shared.Id, [p.ReaderMember]);
        Assert.True(await CanRead(p, removed, p.Owner));

        var closed = p.Removals = new DocumentRemovalState();
        Assert.Equal(503, await ReadStatus(p, removed));
        Assert.True(await Reconcile(p, closed));
        Assert.False(await CanRead(p, removed));
        Assert.True(await CanRead(p, removed, p.Owner));
        await using var db = p.OpenDb();
        Assert.Empty((await new ListDocuments.Handler(p.Access(db)).Handle(new ListDocuments.Query(p.FamilyId, p.Reader, null, 0), default)).Documents);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ALiftedRestrictionKeepsAccessAfterTheRestoreOfAnOlderSnapshot()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        var monday = BackUpVolume(p);
        var removed = await p.SetReaders(shared, [], default);
        var readded = await p.SetReaders(removed, [p.ReaderMember], default);

        Assert.Equal([RemovalReasons.Restricted, RemovalReasons.Lifted], p.Ledger.Records.Select(r => r.ReasonKind));
        Assert.All(p.Ledger.Records, r => Assert.Equal(p.ReaderMember.ToString("D"), r.MemberId));
        Assert.True(await CanRead(p, readded));

        RestoreVolume(p, monday);
        p.Removals = new DocumentRemovalState();
        Assert.True(await Reconcile(p, p.Removals));
        Assert.True(await CanRead(p, readded));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task AFreshReplayHonoursTheLatestRecordWhateverTheOrderOfPasses()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        var id = shared.Id.ToString("D");
        var member = p.ReaderMember.ToString("D");
        await p.Ledger.RecordAsync(new("documents", id, RemovalReasons.Restricted, false, member), default);
        await p.Ledger.RecordAsync(new("documents", id, RemovalReasons.Lifted, false, member), default);
        await p.Ledger.RecordAsync(new("documents", id, RemovalReasons.Restricted, false, member), default);

        var state = p.Removals = new DocumentRemovalState();
        Assert.True(await Reconcile(p, state));
        Assert.False(await CanRead(p, shared));
        Assert.True(await Reconcile(p, state, full: false)); // an incremental pass changes nothing

        await p.Ledger.RecordAsync(new("documents", id, RemovalReasons.Lifted, false, member), default);
        Assert.True(await Reconcile(p, state, full: false));
        Assert.True(await CanRead(p, shared)); // a lift only stops the ledger from denying; the module's audience still lists the member
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ALiftNeverReopensADeletedDocument()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        var removed = await p.SetReaders(shared, [], default);
        await Delete(p, removed);
        await p.Ledger.RecordAsync(new("documents", shared.Id.ToString("D"), RemovalReasons.Lifted, false, p.ReaderMember.ToString("D")), default);

        p.Removals = new DocumentRemovalState();
        Assert.True(await Reconcile(p, p.Removals));
        Assert.False(await CanRead(p, removed));
        Assert.False(await CanRead(p, removed, p.Owner));
        Assert.Contains(shared.Id, p.Removals.Removed);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ReadsStayClosedWhileTheLedgerOfRestrictionsCannotBeRead()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        var removed = await p.SetReaders(shared, [], default);
        var state = p.Removals = new DocumentRemovalState();
        p.Ledger.Unreadable = true;

        Assert.False(await Reconcile(p, state));
        Assert.Equal(503, await ReadStatus(p, removed));
        Assert.Equal(503, await ReadStatus(p, removed, p.Owner));

        p.Ledger.Unreadable = false;
        Assert.True(await Reconcile(p, state));
        Assert.Equal(404, await ReadStatus(p, removed));
        Assert.Equal(200, await ReadStatus(p, removed, p.Owner));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ChangingReadersWritesNothingWhenTheLedgerCannotBeWritten()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        p.Ledger.Unwritable = true;
        Assert.Equal(503, (await Assert.ThrowsAsync<DocumentException>(() => p.SetReaders(shared, [], default))).Status);
        p.Ledger.Unwritable = false;
        Assert.Empty(p.Ledger.Records);
        Assert.True(await CanRead(p, shared)); // ledger first: nothing changed

        p.Ledger.Unreadable = true;
        Assert.Equal(503, (await Assert.ThrowsAsync<DocumentException>(() => p.SetReaders(shared, [], default))).Status);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ARestrictionWhoseChangeDidNotCommitKeepsTheMemberOutUntilAManagerListsThemAgain()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        await p.Ledger.RecordAsync(new("documents", shared.Id.ToString("D"), RemovalReasons.Restricted, false, p.ReaderMember.ToString("D")), default);

        p.Removals = new DocumentRemovalState();
        Assert.True(await Reconcile(p, p.Removals)); // reported, never reopened
        Assert.False(await CanRead(p, shared));

        await p.SetReaders(shared, [p.ReaderMember], default);
        Assert.Equal(RemovalReasons.Lifted, p.Ledger.Records[^1].ReasonKind);
        Assert.True(await CanRead(p, shared));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ARevokedTelegramSearchStaysRevokedAfterTheRestoreOfAnOlderVolume()
    {
        await using var p = await Pilot.CreateAsync();
        var shared = await Shared(p);
        var roster = new[] { new MemberId(p.ReaderMember) };
        p.Storage.RecordAccessSnapshot(new(p.FamilyId, shared.Id, shared.Version, 0, false, [p.ReaderMember], true));
        Assert.Single(GroupSearchable(p, roster));
        var monday = BackUpVolume(p);

        await using (var db = p.OpenDb())
            await new DocumentWriter(db, p.Access(db), db.DocLock(), p.Storage, db.DocEvents(), TimeProvider.System, p.Restrictions)
                .Handle(new RevokeDocumentTelegramSearch.Command(p.FamilyId, p.Owner, shared.Id), default);
        var record = Assert.Single(p.Ledger.Records);
        Assert.Equal(RemovalReasons.Revoked, record.ReasonKind);
        Assert.Equal(RemovalSubjects.TelegramSearch, record.MemberId);
        Assert.Empty(GroupSearchable(p, roster));

        RestoreVolume(p, monday);
        Assert.Single(p.Storage.AccessSnapshots(p.FamilyId), s => s.AllowGroupSearch);
        p.Removals = new DocumentRemovalState();
        Assert.True(await Reconcile(p, p.Removals));
        Assert.Empty(GroupSearchable(p, roster));
        Assert.True(await CanRead(p, shared)); // the revocation ends group search only, not the readers' own access
    }

    private static async Task<DocumentModel> Shared(Pilot p)
    {
        var pdf = await p.CreatePdf(MenuPdf("Private menu: soup."), default);
        return await p.SetReaders(pdf, [p.ReaderMember], default);
    }

    private static async Task<int> ReadStatus(Pilot p, DocumentModel pdf, Guid? user = null)
    {
        await using var db = p.OpenDb();
        try
        {
            await new GetDocument.Handler(p.Access(db)).Handle(new GetDocument.Query(p.FamilyId, user ?? p.Reader, pdf.Id), default);
            return 200;
        }
        catch (DocumentException error) { return error.Status; }
    }

    private static async Task<bool> CanRead(Pilot p, DocumentModel pdf, Guid? user = null) => await ReadStatus(p, pdf, user) == 200;

    private static List<DocumentId> GroupSearchable(Pilot p, MemberId[] roster)
    {
        using var db = p.OpenDb();
        return p.Access(db).ApplyGroupRestrictions(p.Access(db).Active(p.FamilyId).AsNoTracking(), p.FamilyId, roster)
            .Select(document => document.Id).ToList();
    }

    // The private volume as Monday's backup held it: its access snapshots, with their modes.
    private static string BackUpVolume(Pilot p)
    {
        var copy = Path.Combine(Path.GetTempPath(), $"documents-backup-{Guid.NewGuid():N}");
        CopyPrivate(Path.Combine(p.Volume, ".deletions"), copy);
        return copy;
    }

    private static void RestoreVolume(Pilot p, string backup)
    {
        var ledger = Path.Combine(p.Volume, ".deletions");
        if (Directory.Exists(ledger)) Directory.Delete(ledger, recursive: true);
        CopyPrivate(backup, ledger);
    }

    private static void CopyPrivate(string from, string to)
    {
        if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException();
        Directory.CreateDirectory(to, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        if (!Directory.Exists(from)) return;
        foreach (var file in Directory.EnumerateFiles(from).Where(path => !Path.GetFileName(path).StartsWith('.')))
        {
            var target = Path.Combine(to, Path.GetFileName(file));
            File.Copy(file, target, overwrite: true);
            File.SetUnixFileMode(target, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    // The documents database as an older backup held it: the earlier audience, written without any ledger record.
    private static async Task RestoreAudience(Pilot p, Guid documentId, IReadOnlyList<Guid> readers)
    {
        await using var db = p.OpenDb();
        var docs = db.Docs();
        var document = await docs.Set<HouseholdDocument>().SingleAsync(x => x.Id == new DocumentId(documentId));
        document.SetReaders(readers.Select(id => new MemberId(id)).ToHashSet(), DateTime.UtcNow);
        await docs.SaveChangesAsync();
    }
}
