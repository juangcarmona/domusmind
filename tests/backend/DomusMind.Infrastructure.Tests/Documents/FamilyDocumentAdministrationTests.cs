using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using System.Net;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Application.Features.HouseholdAssets;
using DomusMind.Application.Features.Family;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task DocumentFamilyMemberPortReturnsOnlyTheHouseholdRosterAndManagerRole()
    {
        await using var p = await Pilot.CreateAsync();
        await using var db = p.OpenDb();
        var port = new DocumentFamilyMembers(db);

        var members = port.GetMembers(p.FamilyId);
        Assert.Equal(2, members.Count);
        Assert.Contains(members, member => member.AuthUserId == p.Owner && member.IsAdultManager);
        Assert.Contains(members, member => member.AuthUserId == p.Reader && !member.IsAdultManager);
        Assert.Empty(port.GetMembers(Guid.NewGuid()));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DocumentAssetPortFindsOnlyActiveAssetsInTheSameHousehold()
    {
        await using var p = await Pilot.CreateAsync();
        var active = Asset.Create(AssetId.New(), FamilyId.From(p.FamilyId), "Synthetic asset", "Other");
        var archived = Asset.Create(AssetId.New(), FamilyId.From(p.FamilyId), "Archived asset", "Other");
        archived.Archive();
        await using var db = p.OpenDb();
        db.Set<Asset>().AddRange(active, archived);
        await db.SaveChangesAsync();

        var port = new DocumentAssetAvailability(db);
        Assert.True(await port.IsActiveAsync(p.FamilyId, active.Id.Value, default));
        Assert.False(await port.IsActiveAsync(p.FamilyId, archived.Id.Value, default));
        Assert.False(await port.IsActiveAsync(Guid.NewGuid(), active.Id.Value, default));
        Assert.False(await port.IsActiveAsync(p.FamilyId, Guid.NewGuid(), default));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task FamilyUploadIndexesWithoutCheckboxAndIncludesNewMembersButNotOldPrivateFiles()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var privatePdf = await p.CreatePdf(MenuPdf("PRIVATE-SENTINEL"), default);
        await p.SetIndex(index, new(p.FamilyId, p.Owner, privatePdf.Id, true), default);
        var familyPdf = await FamilyPdf(p, p.Reader, "Menú familiar", Guid.NewGuid());
        Assert.True(familyPdf.IsFamilyDocument);
        Assert.True(familyPdf.ShareWithWholeFamily);
        Assert.False(familyPdf.CanManage); // A member uploads; existing managers administer family records.
        await RunWork(p, index);
        Assert.Equal(2, index.Publications.Count);
        var memberResult = await p.Search(index, new(p.FamilyId, p.Reader, "menú", "text"), default);
        Assert.Equal(familyPdf.Id, Assert.Single(memberResult.Passages).DocumentId);
        var scope = await FamilyScope(p);
        await using (var db = p.OpenDb())
        {
            var search = Search(p, db, index);
            var narrow = scope with { IncludeFamilyKnowledge = false };
            Assert.Empty(await search.SearchForGroupAsync("menú", narrow, _ => Task.FromResult<GroupDocumentSearchScope?>(narrow), default));
            Assert.Empty(await search.SearchForGroupAsync("menú", scope, _ => Task.FromResult<GroupDocumentSearchScope?>(narrow), default));
            Assert.Equal(familyPdf.Id, Assert.Single(await search.SearchForGroupAsync("menú", scope,
                _ => Task.FromResult<GroupDocumentSearchScope?>(scope), default)).Passage.DocumentId);
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, privatePdf.Id), default))).Status);
        }
        await using (var db = p.OpenDb())
        {
            var family = await db.Families.SingleAsync();
            var user = Guid.NewGuid();
            family.AddMember(MemberId.New(), MemberName.Create("New child"), MemberRole.Child, false, null, DateTime.UtcNow, user);
            db.AuthUsers.Add(new DomusMind.Infrastructure.Auth.AuthUser { UserId = user, Email = "new-child@fixture.invalid", PasswordHash = "fixture", CreatedAtUtc = DateTime.UtcNow });
            db.UserFamilyAccesses.Add(new DomusMind.Infrastructure.Persistence.UserFamilyAccess { UserId = user, FamilyId = p.FamilyId, GrantedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            Assert.Equal(familyPdf.Id, (await new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, user, familyPdf.Id), default)).Id);
        }
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DurableAdmissionSurvivesOutageAndLostReceiptWithoutDuplicatePublication()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex { Available = false };
        var request = Guid.NewGuid();
        var bytes = MenuPdf("Family menu: soup.");
        var pdf = await FamilyPdf(p, p.Owner, "Menú familiar", request, bytes);
        await RunWork(p, index);
        await using (var db = p.OpenDb())
        {
            Assert.Equal("unavailable", (await db.Set<DocumentIndexWork>().SingleAsync()).State);
            Assert.Equal(pdf.Id, (await new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default)).Id);
        }
        index.Available = true;
        index.LoseNextPublicationReceipt = true;
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Single(index.Publications);
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(2));
        Assert.Single(index.Publications);
        Assert.Equal(pdf.Id, (await FamilyPdf(p, p.Owner, "Menú familiar", request, bytes)).Id);
        await using var check = p.OpenDb();
        Assert.Equal("ready", (await check.Set<DocumentIndexWork>().SingleAsync()).State);
        Assert.Single(await check.Set<HouseholdDocument>().ToListAsync());
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DifferentManagerCanRestrictAndRestoreFamilyScopeWithoutChangingPrivateOwnership()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Reader, "Menú familiar", Guid.NewGuid());
        var legacy = await p.CreatePdf(MenuPdf("Private owner PDF"), default);
        var ownerMember = (await FamilyScope(p)).Roster.Single(x => x.Value != p.ReaderMember);
        await RunWork(p, index);
        await using (var db = p.OpenDb())
        {
            var writer = Writer(p, db);
            var restricted = await writer.Handle(new SetDocumentReadersCommand(p.FamilyId, p.Owner, pdf.Id,
                pdf.Version, [], false), default);
            Assert.False(restricted.ShareWithWholeFamily);
            Assert.Equal(p.ReaderMember, restricted.OwnerId);
            Assert.True(restricted.CanManage);
            var detail = await new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Owner, pdf.Id), default);
            Assert.True(detail.CanManage);
            Assert.Empty(detail.ReaderIds);
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => writer.Handle(
                new SetDocumentReadersCommand(p.FamilyId, p.Reader, pdf.Id, restricted.Version, []), default))).Status);
            Assert.Equal(409, (await Assert.ThrowsAsync<DocumentException>(() => writer.Handle(
                new SetDocumentReadersCommand(p.FamilyId, p.Owner, pdf.Id, pdf.Version, [ownerMember.Value]), default))).Status);
            await writer.Handle(new SetDocumentReadersCommand(p.FamilyId, p.Owner, pdf.Id, restricted.Version,
                [ownerMember.Value]), default); // Acting administrator is a valid explicit reader; actual owner is excluded.
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => writer.Handle(
                new SetDocumentReadersCommand(p.FamilyId, p.Reader, legacy.Id, legacy.Version, []), default))).Status);
        }
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ReplacementQueuesCurrentRevisionAndRevocationDuringSearchDropsEvidence()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Owner, "Menú familiar", Guid.NewGuid());
        await RunWork(p, index);
        var replaced = await p.ReplacePdf(pdf, MenuPdf("New recipe"), default);
        Assert.Empty((await p.Search(index, new(p.FamilyId, p.Reader, "menú", "text"), default)).Passages);
        await RunWork(p, index);
        Assert.Equal(2, Assert.Single((await p.Search(index, new(p.FamilyId, p.Reader, "menú", "text"), default)).Passages).FileRevision);
        index.DuringSearch = async () =>
        {
            index.DuringSearch = null;
            await p.SetReaders(replaced, [], default);
        };
        Assert.Empty((await p.Search(index, new(p.FamilyId, p.Reader, "menú", "text"), default)).Passages);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DeletionIsImmediateDuringOutageAndOlderDatabaseCannotReopenOrRepublishIt()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var request = Guid.NewGuid();
        var pdf = await FamilyPdf(p, p.Owner, "Menú familiar", request);
        await RunWork(p, index);
        index.Available = false;
        await Delete(p, pdf);
        await AssertUnavailable(p, index, pdf);
        Assert.Equal(410, (await Assert.ThrowsAsync<DocumentException>(() => FamilyPdf(p, p.Owner, "Menú familiar", request))).Status);
        await RunWork(p, index);
        Assert.False(Assert.Single(p.Storage.Deletions()).WithdrawalCompleted);
        await using (var db = p.OpenDb())
        {
            // Simulate older SQL rows while retaining the newer application-owned recovery ledger.
            await db.Set<HouseholdDocument>().Where(x => x.Id == new DocumentId(pdf.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.DeletedAtUtc, (DateTime?)null));
            await db.Set<DocumentIndexWork>().ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "queued"));
        }
        await AssertUnavailable(p, index, pdf);
        index.Available = true;
        index.PermanentAcknowledgement = false;
        await RunWork(p, index);
        Assert.False(Assert.Single(p.Storage.Deletions()).WithdrawalCompleted);
        index.PermanentAcknowledgement = true;
        await RunWork(p, index);
        Assert.True(Assert.Single(p.Storage.Deletions()).WithdrawalCompleted);
        Assert.Single(index.Publications);
        Assert.Contains($"document-{pdf.Id:D}", index.RetiredSources);
        Assert.Equal("source_retired", (await Assert.ThrowsAsync<YakerRequestException>(() => index.PublishAsync(
            $"document-{pdf.Id:D}", new("fresh-revision", "text/plain", "Late upload", null, null), default))).Code);
        await Delete(p, pdf); // Idempotent retry never reopens the old upload identity.
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DeletionWhileHerdAwaitsSuppressesTheWholeAnswer()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Owner, "Menú familiar", Guid.NewGuid());
        await RunWork(p, index);
        var herd = new QuestionHerd(async input =>
        {
            await Delete(p, pdf);
            return Answer(new(input.Evidence[0].Id, input.Evidence[0].Text));
        });
        await using var db = p.OpenDb();
        var ask = new AskDocumentQuestion.Handler(Search(p, db, index), herd);
        Assert.Equal(409, (await Assert.ThrowsAsync<DocumentException>(() => ask.Handle(
            new AskDocumentQuestion.Query(p.FamilyId, p.Reader, "¿Qué dice el menú?", "es", null, null), default))).Status);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DurableRestrictionSurvivesOlderSqlAndAFailedPositiveGrant()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Owner, "Menú familiar", Guid.NewGuid());
        await RunWork(p, index);
        var restricted = await p.SetReaders(pdf, [], default);
        await using (var db = p.OpenDb())
        {
            var locks = new DocumentWriteLock(db);
            var events = new FailingDocumentEvents();
            var writer = new WriteDocument(db, p.Access(db), locks, p.Storage, events, TimeProvider.System,
                new IngestDocumentPdf(db, p.Access(db), locks, p.Storage, events, TimeProvider.System));
            await Assert.ThrowsAsync<IOException>(() => writer.Handle(new SetDocumentReadersCommand(
                p.FamilyId, p.Owner, pdf.Id, restricted.Version, [p.ReaderMember]), default));
        }
        await using (var db = p.OpenDb())
            await db.Set<HouseholdDocument>().Where(document => document.Id == new DocumentId(pdf.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(document => document.ShareWithWholeFamily, true)
                    .SetProperty(document => document.Version, pdf.Version));
        await using (var db = p.OpenDb())
        {
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new GetDocument.Handler(p.Access(db))
                .Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);
            var scope = await FamilyScope(p);
            Assert.Empty(await Search(p, db, index).SearchForGroupAsync("menu", scope,
                _ => Task.FromResult<GroupDocumentSearchScope?>(scope), default));
        }
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task NoTextPdfAndExternalReferenceStayUsableWithoutInventedTextOrFetch()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var builder = new UglyToad.PdfPig.Writer.PdfDocumentBuilder(); builder.AddPage(595, 842);
        var imageOnly = await FamilyPdf(p, p.Owner, "Image-only PDF", Guid.NewGuid(), builder.Build());
        await RunWork(p, index);
        Assert.Empty(index.Publications);
        await using var db = p.OpenDb();
        var manager = new ManageDocumentContentIndex(db, p.Access(db), p.Storage, new PdfDocumentTextExtractor(), new DocumentIndexWriteLock(db), index);
        Assert.Equal("no_text", (await manager.Handle(new GetDocumentContentIndexQuery(p.FamilyId, p.Reader, imageOnly.Id), default)).State);
        using var downloaded = (await new DownloadDocument.Handler(p.Access(db), p.Storage)
            .Handle(new DownloadDocument.Query(p.FamilyId, p.Reader, imageOnly.Id), default)).Content;
        Assert.True(downloaded.Length > 0);
        var reference = await Writer(p, db).Handle(new RegisterDocumentReferenceCommand(p.FamilyId, p.Reader, Guid.NewGuid(),
            "External school menu", "Provider link", "https://provider.example.invalid/menu", FamilyDocument: true), default);
        Assert.Equal("https://provider.example.invalid/menu", reference.ExternalUrl);
        Assert.Empty(await db.Set<DocumentIndexWork>().Where(x => x.DocumentId == new DocumentId(reference.Id)).ToListAsync());
        await Delete(p, reference); await RunWork(p, index);
        Assert.Contains($"document-{reference.Id:D}", index.RetiredSources);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ConfirmedRetryableIndexFailureEnrollsFreshRevisionWithoutUserIntervention()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex { FailNextPublication = true, ExactRetirementAcknowledgement = false };
        var pdf = await FamilyPdf(p, p.Owner, "Retryable menu", Guid.NewGuid());
        await RunWork(p, index);
        await using (var db = p.OpenDb())
            Assert.Equal("unavailable", (await db.Set<DocumentIndexWork>().SingleAsync()).State);
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Single(index.Publications); // Bare/unsupported exact withdrawal cannot allocate a replacement.
        index.ExactRetirementAcknowledgement = true;
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(2));
        Assert.Equal(2, index.Publications.Count);
        Assert.Single(index.WithdrawnRevisions);
        await using var check = p.OpenDb();
        Assert.Equal("ready", (await check.Set<DocumentIndexWork>().SingleAsync()).State);
        Assert.Equal(pdf.Id, Assert.Single((await p.Search(index, new(p.FamilyId, p.Reader, "menu", "text"), default)).Passages).DocumentId);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task RevokedAccessWhileWaitingForWriteCannotAdministerFamilyDocument()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Reader, "Family menu", Guid.NewGuid());
        await using var db = p.OpenDb();
        var actual = new DocumentWriteLock(db);
        var locks = new BeforeFenceLock(actual, async () =>
        {
            await using var revoke = p.OpenDb();
            await revoke.UserFamilyAccesses.Where(x => x.UserId == p.Owner && x.FamilyId == p.FamilyId).ExecuteDeleteAsync();
        });
        var error = await Assert.ThrowsAsync<DocumentException>(() => new DeleteDocument.Handler(db, p.Access(db), locks,
            p.Storage, new EventLogWriter(db), TimeProvider.System)
            .Handle(new(p.FamilyId, p.Owner, pdf.Id, pdf.Version), default));
        Assert.Equal(403, error.Status);
        Assert.Empty(p.Storage.Deletions());
        Assert.NotNull(await new GetDocument.Handler(p.Access(db)).Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task FailedOriginalPurgeDoesNotBlockPermanentWithdrawalAndRetriesAfterRestart()
    {
        await using var p = await Pilot.CreateAsync();
        var index = new FamilyIndex();
        var pdf = await FamilyPdf(p, p.Owner, "Family menu", Guid.NewGuid());
        await RunWork(p, index); await Delete(p, pdf);
        var storage = new PurgeFailureStorage(p.Storage);
        await using (var db = p.OpenDb())
        {
            var manager = new ManageDocumentContentIndex(db, p.Access(db), storage, new PdfDocumentTextExtractor(), new DocumentIndexWriteLock(db), index);
            await new DocumentKnowledgeWork(db, storage, manager, TimeProvider.System).ProcessAsync(default);
        }
        Assert.True(Assert.Single(storage.Deletions()).WithdrawalCompleted);
        Assert.Contains($"document-{pdf.Id:D}", index.RetiredSources);
        var file = Assert.Single(storage.Deletions()).FileIds.Single();
        using (var original = p.Storage.OpenPdf(p.FamilyId, file)) Assert.True(original.Length > 0);
        await RunWork(p, index, DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Throws<DocumentException>(() => p.Storage.OpenPdf(p.FamilyId, file));
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DocumentWriterRetainsOrderingAfterSqlCommitUntilRecoveryLedgerFinishes()
    {
        await using var p = await Pilot.CreateAsync();
        await using var first = p.OpenDb();
        await using var second = p.OpenDb();
        var key = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(p.FamilyId.ToByteArray());
        var tx = await new DocumentWriteLock(first).BeginAsync(p.FamilyId, default);
        try
        {
            await tx.CommitAsync(default);
            Assert.False(await second.Database.SqlQuery<bool>(
                $"SELECT pg_try_advisory_xact_lock({1212436292}, {key}) AS \"Value\"").SingleAsync());
        }
        finally { await tx.DisposeAsync(); }
        Assert.True(await second.Database.SqlQuery<bool>(
            $"SELECT pg_try_advisory_xact_lock({1212436292}, {key}) AS \"Value\"").SingleAsync());
    }

    private sealed class BeforeFenceLock(IDocumentWriteLock inner, Func<Task> wait) : IDocumentWriteLock
    {
        public async Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct)
        {
            var tx = await inner.BeginAsync(familyId, ct); await wait(); return tx;
        }
        public Task FenceActorAsync(Guid familyId, Guid userId, CancellationToken ct) => inner.FenceActorAsync(familyId, userId, ct);
    }
    private sealed class PurgeFailureStorage(IDocumentStorage inner) : IDocumentStorage
    {
        public bool IsEnabled => inner.IsEnabled; public bool IsAvailable => inner.IsAvailable;
        public Task<IStagedPdf> StagePdfAsync(Guid familyId, Stream content, long length, CancellationToken ct) => inner.StagePdfAsync(familyId, content, length, ct);
        public Stream OpenPdf(Guid familyId, Guid revisionId) => inner.OpenPdf(familyId, revisionId);
        public IReadOnlyList<Guid> DeletedDocuments(Guid familyId) => inner.DeletedDocuments(familyId);
        public IReadOnlyList<DocumentDeletion> Deletions() => inner.Deletions();
        public IReadOnlyList<DocumentAccessSnapshot> AccessSnapshots(Guid familyId) => inner.AccessSnapshots(familyId);
        public void RecordAccessSnapshot(DocumentAccessSnapshot value) => inner.RecordAccessSnapshot(value);
        public void RecordDeletion(DocumentDeletion value) => inner.RecordDeletion(value);
        public void PurgePdf(Guid familyId, Guid revisionId) => throw new IOException("Synthetic purge outage");
    }

    private sealed class FailingDocumentEvents : DomusMind.Application.Abstractions.Persistence.IEventLogWriter
    {
        public Task WriteAsync(IReadOnlyCollection<DomusMind.Domain.Abstractions.IAggregateRoot> aggregates, CancellationToken ct) =>
            throw new IOException("Synthetic transaction failure before a positive grant commits");
    }

    private static WriteDocument Writer(Pilot p, DomusMind.Infrastructure.Persistence.DomusMindDbContext db)
    {
        var access = p.Access(db); var locks = new DocumentWriteLock(db); var events = new EventLogWriter(db);
        return new(db, access, locks, p.Storage, events, TimeProvider.System,
            new IngestDocumentPdf(db, access, locks, p.Storage, events, TimeProvider.System));
    }
    private static async Task<DocumentModel> FamilyPdf(Pilot p, Guid user, string title, Guid request, byte[]? content = null)
    {
        await using var db = p.OpenDb(); var bytes = content ?? MenuPdf("Family menu: soup.");
        return await Writer(p, db).Handle(new RegisterPdfCommand(p.FamilyId, user, request, title,
            "Family fixture", new MemoryStream(bytes), bytes.Length, FamilyDocument: true), default);
    }
    private static SearchDocumentContent Search(Pilot p, DomusMind.Infrastructure.Persistence.DomusMindDbContext db, IYakerClient index) =>
        new(db, p.Access(db), new PdfDocumentTextExtractor(), index);
    private static async Task RunWork(Pilot p, IYakerClient index, DateTimeOffset? now = null)
    {
        await using var db = p.OpenDb(); var storage = p.Storage;
        var manager = new ManageDocumentContentIndex(db, p.Access(db), storage, new PdfDocumentTextExtractor(), new DocumentIndexWriteLock(db), index);
        await new DocumentKnowledgeWork(db, storage, manager, new WorkClock(now ?? DateTimeOffset.UtcNow)).ProcessAsync(default);
    }
    private static async Task Delete(Pilot p, DocumentModel pdf)
    {
        await using var db = p.OpenDb();
        await new DeleteDocument.Handler(db, p.Access(db), new DocumentWriteLock(db), p.Storage, new EventLogWriter(db), TimeProvider.System)
            .Handle(new(p.FamilyId, p.Owner, pdf.Id, pdf.Version), default);
    }
    private static async Task AssertUnavailable(Pilot p, IYakerClient index, DocumentModel pdf)
    {
        await using var db = p.OpenDb(); var reader = new GetDocument.Handler(p.Access(db));
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => reader.Handle(new GetDocument.Query(p.FamilyId, p.Reader, pdf.Id), default))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => new DownloadDocument.Handler(p.Access(db), p.Storage)
            .Handle(new DownloadDocument.Query(p.FamilyId, p.Owner, pdf.Id), default))).Status);
        Assert.Empty((await new ListDocuments.Handler(p.Access(db))
            .Handle(new ListDocuments.Query(p.FamilyId, p.Reader, null, 0), default)).Documents);
        if (index is FamilyIndex { Available: true }) Assert.Empty((await p.Search(index, new(p.FamilyId, p.Reader, "menu", "text"), default)).Passages);
    }
    private static async Task<GroupDocumentSearchScope> FamilyScope(Pilot p)
    {
        await using var db = p.OpenDb();
        return new(p.FamilyId, Guid.NewGuid(), 1, (await db.Families.Include(x => x.Members).SingleAsync()).Members.Select(x => x.Id).ToArray(), true);
    }
    private sealed class WorkClock(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now; }
    private sealed class FamilyIndex : IYakerClient
    {
        public Dictionary<string, YakerPublication> Publications { get; } = [];
        private readonly Dictionary<string, YakerOperation> _operations = [];
        public HashSet<string> RetiredSources { get; } = [];
        public bool Available { get; set; } = true;
        public bool LoseNextPublicationReceipt { get; set; }
        public bool FailNextPublication { get; set; }
        public HashSet<string> WithdrawnRevisions { get; } = [];
        public bool PermanentAcknowledgement { get; set; } = true;
        public bool ExactRetirementAcknowledgement { get; set; } = true;
        public Func<Task>? DuringSearch { get; set; }
        private void RequireAvailable() { if (!Available) throw new HttpRequestException("Synthetic unavailable"); }
        public Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication, CancellationToken ct)
        {
            RequireAvailable();
            if (RetiredSources.Contains(sourceKey)) throw new YakerRequestException(HttpStatusCode.Conflict, "source_retired", false);
            if (_operations.TryGetValue(publication.Revision, out var existing)) return Task.FromResult(existing);
            Publications[publication.Revision] = publication;
            var failed = FailNextPublication; FailNextPublication = false;
            var result = new YakerOperation(Guid.NewGuid(), sourceKey, publication.Revision, failed ? "failed" : "ready",
                failed ? null : publication.Revision, failed ? new YakerFailure("synthetic_transient", true) : null);
            _operations[publication.Revision] = result;
            if (LoseNextPublicationReceipt) { LoseNextPublicationReceipt = false; throw new IOException("Synthetic lost acknowledgement"); }
            return Task.FromResult(result);
        }
        public Task<YakerOperation> GetOperationAsync(Guid id, CancellationToken ct) { RequireAvailable(); return Task.FromResult(_operations.Values.Single(x => x.Id == id)); }
        public async Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit, IReadOnlyList<YakerSourceRevision> revisions, CancellationToken ct)
        {
            RequireAvailable();if (DuringSearch is not null) await DuringSearch();
            return revisions.Where(pair => !RetiredSources.Contains(pair.SourceKey) && Publications.ContainsKey(pair.Revision))
                .Select(pair => new YakerPassage(Publications[pair.Revision].Text, pair.SourceKey, pair.Revision, null, 1, 1)).ToArray();
        }
        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit, CancellationToken ct) => throw new InvalidOperationException("Broad search forbidden");
        public Task WithdrawAsync(string key, string revision, CancellationToken ct) { WithdrawnRevisions.Add(revision); return Task.CompletedTask; }
        public Task<bool> RetireExactRevisionAsync(string key, string revision, CancellationToken ct) => Task.FromResult(ExactRetirementAcknowledgement);
        public Task<YakerSourceRetirement> RetireSourceAsync(string key, CancellationToken ct)
        { RequireAvailable();if (PermanentAcknowledgement) RetiredSources.Add(key);return Task.FromResult(new YakerSourceRetirement(PermanentAcknowledgement)); }
    }
}
