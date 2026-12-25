using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task SynopsisIsQueuedAfterUploadAndEditableOnlyByTheCurrentDocumentManager()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Reader, "School", Guid.NewGuid());
        var pending = await Synopsis(p, p.Reader, pdf.Id);
        Assert.Equal("pending", pending.State);
        await SynopsisWork(p, new SynopsisGenerator());
        var generated = await Synopsis(p, p.Reader, pdf.Id);
        Assert.Equal("ready", generated.State);
        Assert.Equal("Horario del comedor de diciembre de 2026.", generated.Text);
        Assert.Equal(1, generated.FileRevision);
        Assert.NotNull(generated.GeneratedAtUtc);
        await using var db = p.OpenDb();
        var manage = SynopsisManager(p, db);
        var edit = new UpdateDocumentSynopsisRequest(1, pdf.Version, generated.Version, "Horario corregido por la familia.");
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => manage.Handle(new UpdateDocumentSynopsis.Command(p.FamilyId, p.Reader, pdf.Id, edit), default))).Status);
        var saved = await manage.Handle(new UpdateDocumentSynopsis.Command(p.FamilyId, p.Owner, pdf.Id, edit), default);
        Assert.Equal("manual", saved.Source);
        Assert.Equal(edit.Text, saved.Text);
        Assert.Equal(409, (await Assert.ThrowsAsync<DocumentException>(() => manage.Handle(new UpdateDocumentSynopsis.Command(p.FamilyId, p.Owner, pdf.Id, edit), default))).Status);
        await SynopsisWork(p, new SynopsisGenerator());
        Assert.Equal(edit.Text, (await Synopsis(p, p.Reader, pdf.Id)).Text);
        var results = await new ListDocuments.Handler(p.Access(db), db)
            .Handle(new ListDocuments.Query(p.FamilyId, p.Reader, "corregido", 0), default);
        Assert.Equal(edit.Text, Assert.Single(results.Documents).Synopsis!.Text);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ManualEditDuringInferenceWinsAndASecondWorkerCannotClaimTheSameLease()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "School", Guid.NewGuid());
        var other = new SynopsisGenerator();
        var generator = new SynopsisGenerator(async () =>
        {
            await SynopsisWork(p, other);
            var before = await Synopsis(p, p.Owner, pdf.Id);
            await using var db = p.OpenDb();
            await SynopsisManager(p, db).Handle(new UpdateDocumentSynopsis.Command(p.FamilyId, p.Owner, pdf.Id,
                new(1, pdf.Version, before.Version, "Mi descripción manual.")), default);
        });
        await SynopsisWork(p, generator);
        Assert.Equal(0, other.Calls);
        Assert.Equal("Mi descripción manual.", (await Synopsis(p, p.Reader, pdf.Id)).Text);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task ReplacementFencesTheOldSynopsisAndQueuesTheNewRevision()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "School", Guid.NewGuid());
        DocumentModel? replacement = null;
        await SynopsisWork(p, new SynopsisGenerator(async () => replacement = await p.ReplacePdf(pdf, MenuPdf("New file content"), default)));
        var current = await Synopsis(p, p.Reader, pdf.Id);
        Assert.Equal(2, current.FileRevision);
        Assert.Null(current.Text);
        Assert.Equal("pending", current.State);
        await using var db = p.OpenDb();
        var error = await Assert.ThrowsAsync<DocumentException>(() => SynopsisManager(p, db).Handle(
            new UpdateDocumentSynopsis.Command(p.FamilyId, p.Owner, pdf.Id, new(1, pdf.Version, 1, "Stale correction")), default));
        Assert.Equal(409, error.Status);
        Assert.Equal(2, replacement!.Revision);
        Assert.Equal("stale", (await db.Set<DocumentSynopsis>().SingleAsync(s => s.FileRevision == 1)).State);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task PermissionRevocationDuringGenerationDiscardsOutputAndDeniesTheFormerReader()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "School", Guid.NewGuid());
        await SynopsisWork(p, new SynopsisGenerator(async () => await p.SetReaders(pdf, [], default)));
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => Synopsis(p, p.Reader, pdf.Id))).Status);
        var owner = await Synopsis(p, p.Owner, pdf.Id);
        Assert.Null(owner.Text);
        Assert.Equal("pending", owner.State);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task DeleteDuringGenerationRemovesTheSynopsisAndPreventsLatePublication()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "School", Guid.NewGuid());
        await SynopsisWork(p, new SynopsisGenerator(async () =>
        {
            await using var db = p.OpenDb();
            await new DeleteDocument.Handler(db, p.Access(db), new DocumentWriteLock(db), p.Storage, new EventLogWriter(db), TimeProvider.System)
                .Handle(new DeleteDocument.Command(p.FamilyId, p.Owner, pdf.Id, pdf.Version), default);
        }));
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => Synopsis(p, p.Owner, pdf.Id))).Status);
        await using var check = p.OpenDb();
        Assert.Empty(await check.Set<DocumentSynopsis>().ToListAsync());
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task UnavailableInferenceDoesNotUndoTheOriginalAndAnExpiredLeaseIsRecovered()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await FamilyPdf(p, p.Owner, "School", Guid.NewGuid());
        await SynopsisWork(p, new SynopsisGenerator { Available = false });
        Assert.Equal("unavailable", (await Synopsis(p, p.Owner, pdf.Id)).State);
        await using (var db = p.OpenDb())
        {
            using var original = (await new DownloadDocument.Handler(p.Access(db), p.Storage).Handle(new DownloadDocument.Query(p.FamilyId, p.Reader, pdf.Id), default)).Content;
            Assert.True(original.Length > 0);
            await db.Set<DocumentSynopsis>().ExecuteUpdateAsync(set => set.SetProperty(s => s.State, "processing")
                .SetProperty(s => s.NextAttemptAtUtc, DateTime.MinValue));
        }
        await SynopsisWork(p, new SynopsisGenerator());
        Assert.Equal("ready", (await Synopsis(p, p.Reader, pdf.Id)).State);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task PrivateAndForeignDocumentsNeverExposeSynopsesAndUnreadableOutputStaysEmpty()
    {
        await using var p = await Pilot.CreateAsync();
        var pdf = await p.CreatePdf(MenuPdf("Private document"), default);
        await SynopsisWork(p, new SynopsisGenerator { Unreadable = true });
        var unreadable = await Synopsis(p, p.Owner, pdf.Id);
        Assert.Equal("unreadable", unreadable.State);
        Assert.Null(unreadable.Text);
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() => Synopsis(p, p.Reader, pdf.Id))).Status);
        await using var other = await Pilot.CreateAsync();
        await using var db = p.OpenDb();
        Assert.Equal(403, (await Assert.ThrowsAsync<DocumentException>(() => SynopsisReader(p, db)
            .Handle(new GetDocumentSynopsis.Query(p.FamilyId, other.Owner, pdf.Id), default))).Status);
    }

    [Fact]
    public async Task NativeTextCanDescribeTheDocumentWithoutInvokingTheRasterizerAndLongDocumentsAreExplicitlyBounded()
    {
        var input = new PdfSynopsisInput();
        using var original = new MemoryStream(MenuPdf("School menu for December 2026. A synthetic document with enough native text."));
        var native = await input.ReadAsync(original, default);
        Assert.Contains("December 2026", native.Text);
        Assert.Empty(native.PngPages);
        var pdf = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        for (var i = 0; i < 9; i++) pdf.AddPage(595, 842);
        using var longPdf = new MemoryStream(pdf.Build());
        Assert.Equal("document_synopsis_too_large", (await Assert.ThrowsAsync<DocumentException>(() => input.ReadAsync(longPdf, default))).Code);
    }

    private static UpdateDocumentSynopsis.Handler SynopsisManager(Pilot p, DomusMind.Infrastructure.Persistence.DomusMindDbContext db) =>
        new(db, p.Access(db), new DocumentWriteLock(db));

    private static GetDocumentSynopsis.Handler SynopsisReader(Pilot p, DomusMind.Infrastructure.Persistence.DomusMindDbContext db) =>
        new(db, p.Access(db), new SynopsisGenerator());

    private static async Task<DocumentSynopsisModel> Synopsis(Pilot p, Guid user, Guid id)
    {
        await using var db = p.OpenDb();
        return await SynopsisReader(p, db).Handle(new GetDocumentSynopsis.Query(p.FamilyId, user, id), default);
    }

    private static async Task SynopsisWork(Pilot p, SynopsisGenerator generator)
    {
        await using var db = p.OpenDb();
        await new DocumentSynopsisWork(db, p.Access(db), p.Storage, new DocumentWriteLock(db), new SynopsisInput(), TimeProvider.System, generator).ProcessAsync(default);
    }

    private sealed class SynopsisInput : IDocumentSynopsisInput
    {
        public Task<DocumentSynopsisInput> ReadAsync(Stream pdf, CancellationToken ct) => Task.FromResult(new DocumentSynopsisInput("Synthetic document text", []));
    }
    private sealed class SynopsisGenerator(Func<Task>? during = null) : IDocumentSynopsisGenerator
    {
        public bool Available = true;
        public bool Unreadable;
        public int Calls;
        public async Task<GeneratedDocumentSynopsis?> GenerateAsync(Guid familyId, Guid documentId, Guid fileId, DocumentSynopsisInput input, CancellationToken ct)
        {
            Calls++;
            if (during is not null) await during();
            return !Available ? null : new(Unreadable ? "unreadable" : "ready", Unreadable ? null : "Horario del comedor de diciembre de 2026.", "qwen4-synopsis-v1");
        }
    }
}
