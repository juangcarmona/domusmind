using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Infrastructure.Tests.Documents;

/// <summary>A removal ledger kept in memory, standing in for the ledger database that no restore of the core touches (ADR-0027).</summary>
public sealed class InMemoryRemovalLedger : IRemovalLedger
{
    private readonly List<RemovalRecord> _records = [];

    public bool Unreadable { get; set; }

    public bool Unwritable { get; set; }

    public int VisibleRecords { get; set; } = int.MaxValue;

    public IReadOnlyList<RemovalRecord> Records => _records;

    public Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken cancellationToken)
    {
        if (Unwritable) throw new IOException("Synthetic ledger outage");
        var record = new RemovalRecord(_records.Count + 1, removal.SourceKind, removal.SourceId, removal.ReasonKind, DateTimeOffset.UtcNow, removal.Retired, removal.MemberId);
        _records.Add(record);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken) =>
        Unreadable ? throw new IOException("Synthetic ledger outage")
            : Task.FromResult<IReadOnlyList<RemovalRecord>>(_records.Take(VisibleRecords).Where(r => r.Sequence > afterSequence).ToArray());

    public Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken) =>
        Unreadable ? throw new IOException("Synthetic ledger outage") : Task.FromResult<IReadOnlyList<RemovalRecord>>(_records.Take(VisibleRecords).ToArray());
}

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task DeletingADocumentWritesTheRemovalLedgerBeforeTheDocumentIsDeleted()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "Family menu", Guid.NewGuid());
        p.Ledger.Unwritable = true;
        Assert.Equal(503, (await Assert.ThrowsAsync<DocumentException>(() => Delete(p, pdf))).Status);
        Assert.Empty(p.Storage.Deletions()); // Nothing was removed: the ledger is the first write.
        await using (var db = p.OpenDb())
            Assert.Null((await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync()).DeletedAtUtc);

        p.Ledger.Unwritable = false;
        await Delete(p, pdf);
        var record = Assert.Single(p.Ledger.Records);
        Assert.Equal("documents", record.SourceKind);
        Assert.Equal(pdf.Id.ToString("D"), record.SourceId);
        Assert.Equal(RemovalReasons.Deleted, record.ReasonKind);
        Assert.True(record.Retired);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task AnOlderRestoredSnapshotCannotServeADocumentTheLedgerNames()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Owner, "Family menu", Guid.NewGuid());
        await RunWork(p, index);
        Assert.Single(index.Publications);
        var file = (await Revisions(p, pdf.Id)).Single();
        using (var original = p.Storage.OpenPdf(p.FamilyId, file)) Assert.True(original.Length > 0);

        // Monday's backup holds the live document; Tuesday it is deleted; Wednesday Monday's backup is restored over the
        // database and over the private volume, whose own deletion marker goes back with it. Only the ledger was not restored.
        await Delete(p, pdf);
        await RestoreMondaysBackup(p, pdf);
        Assert.Empty(p.Storage.Deletions());
        Assert.Single(p.Ledger.Records);

        // Until the module has applied the ledger its reads are closed, never open on the restored data.
        var closed = p.Removals = new DocumentRemovalState();
        await using (var db = p.OpenDb())
            Assert.Equal(503, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);

        Assert.True(await Reconcile(p, closed));
        await AssertUnavailable(p, index, pdf);
        await using (var db = p.OpenDb())
        {
            Assert.NotNull((await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync()).DeletedAtUtc);
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new DownloadDocument.Handler(p.Access(db), p.Storage)
                .Handle(new DownloadDocument.Query(p.FamilyId, p.Owner, pdf.Id), default))).Status);
        }

        // The derived data follows: the original is purged and the index source is retired for good.
        Assert.Single(p.Storage.Deletions());
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Throws<DocumentException>(() => p.Storage.OpenPdf(p.FamilyId, file));
        Assert.Contains($"document-{pdf.Id:D}", index.RetiredSources);
        Assert.Empty((await p.Search(index, new(p.FamilyId, p.Reader, "menu", "text"), default)).Passages);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ADocumentTheLedgerNamesStaysClosedEvenWhenTheRestoredDatabaseDoesNotKnowIt()
    {
        await using var p = await Pilot.CreateAsync();
        var unknown = Guid.NewGuid();
        await p.Ledger.RecordAsync(new("documents", unknown.ToString("D"), RemovalReasons.Deleted, true), default);
        await p.Ledger.RecordAsync(new("calendar", Guid.NewGuid().ToString("D"), RemovalReasons.Deleted, true), default);
        var state = new DocumentRemovalState();
        Assert.True(await Reconcile(p, state));
        Assert.Equal([unknown], state.Removed);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ReadsStayClosedWhileTheLedgerCannotBeReadAndReopenWhenItCan()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "Family menu", Guid.NewGuid());
        var state = p.Removals = new DocumentRemovalState();
        p.Ledger.Unreadable = true;
        Assert.False(await Reconcile(p, state));
        await using (var db = p.OpenDb())
            Assert.Equal(503, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);

        p.Ledger.Unreadable = false;
        Assert.True(await Reconcile(p, state));
        await using (var db = p.OpenDb())
            Assert.Equal(pdf.Id, (await new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default)).Id);

        // A record that arrives while running closes the document without a restart; an unreadable ledger closes reads again.
        await p.Ledger.RecordAsync(new("documents", pdf.Id.ToString("D"), RemovalReasons.Deleted, true), default);
        Assert.True(await Reconcile(p, state, full: false));
        await using (var db = p.OpenDb())
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);
        p.Ledger.Unreadable = true;
        Assert.False(await Reconcile(p, state, full: false));
        Assert.False(state.IsOpen);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task A_missing_applied_removal_closes_the_document_gate()
    {
        // BR-REMOVAL-SURVIVES-RESTORE: an older ledger must not reopen document reads.
        await using var p = await Pilot.CreateAsync();
        var state = p.Removals = new DocumentRemovalState();
        var pdf = await FamilyPdf(p, p.Owner, "Family menu", Guid.NewGuid());
        await Delete(p, pdf);
        Assert.True(await Reconcile(p, state));

        p.Ledger.VisibleRecords = 0;
        Assert.False(await Reconcile(p, state, full: false));
        Assert.Equal(503, Assert.Throws<DocumentException>(state.RequireOpen).Status);

        p.Ledger.VisibleRecords = int.MaxValue;
        Assert.True(await Reconcile(p, state));
        Assert.True(state.IsOpen);
    }

    private static async Task<bool> Reconcile(Pilot p, DocumentRemovalState state, bool full = true)
    {
        await using var db = p.OpenDb();
        return await new DocumentRemovalReconciler(db.Docs(), p.Storage, p.Ledger, state, NullLogger<DocumentRemovalReconciler>.Instance)
            .ReconcileAsync(full, default);
    }

    private static async Task<Guid[]> Revisions(Pilot p, Guid documentId)
    {
        await using var db = p.OpenDb();
        var document = await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync(x => x.Id == new DocumentId(documentId));
        return document.Revisions.Select(r => r.Id).ToArray();
    }

    // Puts back what Monday's backup held: the live document row and an empty private ledger directory.
    private static async Task RestoreMondaysBackup(Pilot p, DocumentModel pdf)
    {
        await using (var db = p.OpenDb())
        {
            var id = pdf.Id;
            await db.Docs().Set<HouseholdDocument>().Where(x => x.Id == new DocumentId(id))
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.DeletedAtUtc, (DateTime?)null));
        }
        var ledger = Path.Combine(p.Volume, ".deletions");
        if (Directory.Exists(ledger)) Directory.Delete(ledger, recursive: true);
    }
}
