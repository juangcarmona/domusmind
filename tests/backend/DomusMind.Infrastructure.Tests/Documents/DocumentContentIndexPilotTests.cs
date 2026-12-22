using System.Net;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Integrations.Knowledge;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed class DocumentContentPilotFactAttribute : FactAttribute
{
    public DocumentContentPilotFactAttribute()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("DOMUSMIND_YAKER_RESTRICTED_LIVE_TEST") != "1" ||
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Requires a Linux private volume, disposable PostgreSQL and the isolated restricted Yaker pilot.";
    }
}

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentContentPilotFact]
    public async Task MenuPdf_PublishesPageMap_RevalidatesRevocation_ReplacesAndWithdraws()
    {
        await using var services = PilotYaker();
        var yaker = services.GetRequiredService<IYakerClient>();
        await using var pilot = await Pilot.CreateAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var original = MenuPdf("Lunes: lentejas, arroz y pera.", "Martes: sopa y tortilla.");
        var doc = await pilot.CreatePdf(original, ct);
        var sourceKey = $"document-{doc.Id:D}";
        var ownerQuery = new SearchDocumentContentQuery(pilot.FamilyId, pilot.Owner, "lentejas", "text");
        var readerQuery = ownerQuery with { UserId = pilot.Reader };
        var enroll = new SetDocumentContentIndexCommand(pilot.FamilyId, pilot.Owner, doc.Id, true);

        try
        {
            Assert.Empty((await pilot.Search(yaker, ownerQuery, ct)).Passages);

            // Lose the response after Yaker accepts the publication. The next request resumes
            // the database revision and receives the same remote operation.
            var lost = new InterceptedYaker(yaker) { LosePublicationReceipt = true };
            var unavailable = await Assert.ThrowsAsync<DocumentException>(() => pilot.SetIndex(lost, enroll, ct));
            Assert.Equal(503, unavailable.Status);
            var firstRevision = Assert.IsType<string>(await pilot.SourceRevision(doc.Id, ct));
            await WaitReady(pilot, yaker, enroll, ct);
            Assert.Equal(firstRevision, await pilot.SourceRevision(doc.Id, ct));
            Assert.Empty((await pilot.Search(yaker, readerQuery, ct)).Passages);
            Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() =>
                pilot.SetIndex(yaker, enroll with { UserId = pilot.Reader }, ct))).Status);

            doc = await pilot.SetReaders(doc, [pilot.ReaderMember], ct);
            foreach (var mode in new[] { "text", "semantic" })
            {
                var hit = Assert.Single((await pilot.Search(yaker, readerQuery with { Mode = mode }, ct)).Passages);
                Assert.Equal(doc.Id, hit.DocumentId);
                Assert.Equal(1, hit.FileRevision);
                Assert.Equal(1, hit.StartPage);
                Assert.Equal(2, hit.EndPage);
                Assert.Contains("lentejas", hit.Text);
            }

            var revoked = new InterceptedYaker(yaker) { BeforeProjection = async hits =>
            {
                Assert.Single(hits);
                doc = await pilot.SetReaders(doc, [], ct);
            } };
            Assert.Empty((await pilot.Search(revoked, readerQuery, ct)).Passages);
            await using (var db = pilot.OpenDb())
            {
                var reader = new ReadDocument(pilot.Access(db), pilot.Storage);
                Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() =>
                    reader.Handle(new DownloadDocumentQuery(pilot.FamilyId, pilot.Reader, doc.Id), ct))).Status);
            }

            var changed = MenuPdf("Lunes: garbanzos y naranjas.", "Martes: pescado con arroz.");
            doc = await pilot.ReplacePdf(doc, changed, ct);
            Assert.Empty((await pilot.Search(yaker, ownerQuery, ct)).Passages);
            await WaitReady(pilot, yaker, enroll, ct);
            var revision = Assert.IsType<string>(await pilot.SourceRevision(doc.Id, ct));
            Assert.NotEqual(firstRevision, revision);
            var newHit = Assert.Single((await pilot.Search(yaker, ownerQuery with { Query = "garbanzos" }, ct)).Passages);
            Assert.Equal(2, newHit.FileRevision);
            Assert.Empty(await yaker.SearchRestrictedAsync("lentejas", YakerSearchMode.Text, 5,
                [new(sourceKey, firstRevision)], ct));

            Assert.Equal("disabled", (await pilot.SetIndex(yaker, enroll with { Enabled = false }, ct)).State);
            Assert.Empty(await yaker.SearchRestrictedAsync("garbanzos", YakerSearchMode.Semantic, 5,
                [new(sourceKey, revision)], ct));
            await using (var db = pilot.OpenDb())
            {
                var reader = new ReadDocument(pilot.Access(db), pilot.Storage);
                var download = await reader.Handle(new DownloadDocumentQuery(pilot.FamilyId, pilot.Owner, doc.Id), ct);
                await using var stream = download.Content;
                using var buffer = new MemoryStream();
                await stream.CopyToAsync(buffer, ct);
                Assert.Equal(changed, buffer.ToArray());
            }
        }
        finally
        {
            await pilot.SetIndex(yaker, enroll with { Enabled = false }, CancellationToken.None);
        }
    }

    [DocumentContentPilotFact]
    public async Task UnknownAdmissionRequiresRetirementReceiptAndFencesLatePublication()
    {
        await using var services = PilotYaker();
        var yaker = services.GetRequiredService<IYakerClient>();
        await using var pilot = await Pilot.CreateAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var doc = await pilot.CreatePdf(MenuPdf("Martes: garbanzos y pera."), ct);
        var sourceKey = $"document-{doc.Id:D}";
        var enroll = new SetDocumentContentIndexCommand(pilot.FamilyId, pilot.Owner, doc.Id, true);
        var withdraw = enroll with { Enabled = false };
        var query = new SearchDocumentContentQuery(pilot.FamilyId, pilot.Owner, "garbanzos", "text");

        try
        {
            var legacy = new InterceptedYaker(yaker) { LosePublicationBeforeAdmission = true, LegacyRetirement = true };
            Assert.Equal("document_index_unavailable", (await Assert.ThrowsAsync<DocumentException>(() =>
                pilot.SetIndex(legacy, enroll, ct))).Code);
            var delayed = Assert.IsType<YakerPublication>(legacy.HeldPublication);
            Assert.Equal(delayed.Revision, await pilot.SourceRevision(doc.Id, ct));
            Assert.Equal("document_index_withdrawal_unconfirmed", (await Assert.ThrowsAsync<DocumentException>(() =>
                pilot.SetIndex(legacy, withdraw, ct))).Code);

            await using (var db = pilot.OpenDb())
            {
                var index = await db.Set<DocumentContentIndex>().SingleAsync(ct);
                Assert.Equal("withdrawing", index.State);
                Assert.Null(index.OperationId);
            }
            Assert.Empty((await pilot.Search(legacy, query, ct)).Passages);
            Assert.Empty(legacy.LastScope);

            Assert.Equal("disabled", (await pilot.SetIndex(yaker, withdraw, ct)).State);
            Assert.True(await yaker.RetireExactRevisionAsync(sourceKey, delayed.Revision, ct));
            var late = await Assert.ThrowsAsync<YakerRequestException>(() => yaker.PublishAsync(sourceKey, delayed, ct));
            Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
            Assert.Equal("revision_reused", late.Code);
            Assert.Empty(await yaker.SearchRestrictedAsync("garbanzos", YakerSearchMode.Text, 5,
                [new(sourceKey, delayed.Revision)], ct));

            await WaitReady(pilot, yaker, enroll, ct);
            var reenrolled = Assert.IsType<string>(await pilot.SourceRevision(doc.Id, ct));
            Assert.NotEqual(delayed.Revision, reenrolled);
            var observer = new InterceptedYaker(yaker);
            var hit = Assert.Single((await pilot.Search(observer, query, ct)).Passages);
            Assert.Equal(doc.Id, hit.DocumentId);
            Assert.Equal(1, hit.FileRevision);
            Assert.Equal(new YakerSourceRevision(sourceKey, reenrolled), Assert.Single(observer.LastScope));
        }
        finally
        {
            await pilot.SetIndex(yaker, withdraw, CancellationToken.None);
        }
    }

    private static ServiceProvider PilotYaker()
    {
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var services = new ServiceCollection().AddYakerIntegration(config).BuildServiceProvider();
        var options = services.GetRequiredService<IOptions<YakerOptions>>().Value;
        Assert.True(new Uri(options.BaseUrl).IsLoopback);
        Assert.True(new Uri(options.TokenEndpoint).IsLoopback);
        Assert.Equal("household-documents-pilot", options.Domain);
        return services;
    }

    [Fact]
    public void TextLayer_NormalizesLinesAndRecordsPages_WithoutOcr()
    {
        var extractor = new PdfDocumentTextExtractor();
        using var pdf = new MemoryStream(MenuPdf("Lunes: lentejas.", "Martes: tortilla."));
        var extraction = extractor.Extract(pdf, default);
        Assert.Equal("Lunes: lentejas.\nMartes: tortilla.", extraction.Text);
        Assert.Equal([1, 2], extraction.LinePages);

        using var blank = new MemoryStream(MenuPdf("", ""));
        Assert.Equal("document_index_no_text", Assert.Throws<DocumentException>(() => extractor.Extract(blank, default)).Code);
    }

    private static async Task WaitReady(Pilot pilot, IYakerClient yaker, SetDocumentContentIndexCommand enroll, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var status = await pilot.SetIndex(yaker, enroll, ct);
            if (status.State == "ready") return;
            Assert.Equal("pending", status.State);
            await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
        }
        throw new TimeoutException("The Yaker Documents pilot did not finish in time.");
    }

    private static byte[] MenuPdf(params string[] pages)
    {
        var pdf = new PdfDocumentBuilder();
        var font = pdf.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = pdf.AddPage(595, 842);
            if (text.Length != 0) page.AddText(text, 14, new PdfPoint(42, 760), font);
        }
        return pdf.Build();
    }

    private sealed class InterceptedYaker(IYakerClient client) : IYakerClient
    {
        public bool LosePublicationReceipt { get; init; }
        public bool LosePublicationBeforeAdmission { get; init; }
        public bool LegacyRetirement { get; init; }
        public YakerPublication? HeldPublication { get; private set; }
        public IReadOnlyList<YakerSourceRevision> LastScope { get; private set; } = [];
        public Func<IReadOnlyList<YakerPassage>, Task>? BeforeProjection { get; init; }

        public async Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication, CancellationToken ct)
        {
            if (LosePublicationBeforeAdmission)
            {
                HeldPublication = publication;
                throw new HttpRequestException("Synthetic publication delayed until after withdrawal.");
            }

            var operation = await client.PublishAsync(sourceKey, publication, ct);
            if (LosePublicationReceipt) throw new HttpRequestException("Synthetic lost publication response.");
            return operation;
        }

        public Task<YakerOperation> GetOperationAsync(Guid operationId, CancellationToken ct) =>
            client.GetOperationAsync(operationId, ct);
        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit, CancellationToken ct) =>
            throw new InvalidOperationException("The restricted document workflow used broad search.");
        public Task WithdrawAsync(string sourceKey, string expectedRevision, CancellationToken ct) =>
            client.WithdrawAsync(sourceKey, expectedRevision, ct);

        public Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision, CancellationToken ct) =>
            LegacyRetirement ? Task.FromResult(false) : client.RetireExactRevisionAsync(sourceKey, expectedRevision, ct);

        public async Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode,
            int limit, IReadOnlyList<YakerSourceRevision> revisions, CancellationToken ct)
        {
            LastScope = revisions.ToArray();
            var hits = await client.SearchRestrictedAsync(query, mode, limit, revisions, ct);
            if (BeforeProjection is not null) await BeforeProjection(hits);
            return hits;
        }
    }

    private sealed class Pilot : IAsyncDisposable
    {
        private readonly string _admin = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!;
        private readonly string _schema = $"documents_index_{Guid.NewGuid():N}";
        private readonly string _volume = Path.Combine(Path.GetTempPath(), $"documents-index-{Guid.NewGuid():N}");
        private readonly PdfDocumentTextExtractor _extractor = new();
        public Guid FamilyId { get; } = Guid.NewGuid();
        public Guid Owner { get; } = Guid.NewGuid();
        public Guid Reader { get; } = Guid.NewGuid();
        public Guid ReaderMember { get; } = Guid.NewGuid();
        public IDocumentStorage Storage => new PrivateDocumentVolume(Options.Create(
            new DocumentPilotOptions { SyntheticPilotEnabled = true, PilotRoot = _volume }));

        public static async Task<Pilot> CreateAsync()
        {
            if (!OperatingSystem.IsLinux()) throw new PlatformNotSupportedException();
            var pilot = new Pilot();
            Directory.CreateDirectory(pilot._volume, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            await pilot.SchemaAsync($"CREATE SCHEMA \"{pilot._schema}\"");
            try
            {
                await pilot.SeedAsync();
                return pilot;
            }
            catch
            {
                await pilot.DisposeAsync();
                throw;
            }
        }

        private async Task SeedAsync()
        {
            await using var db = OpenDb();
            await db.Database.MigrateAsync();
            var now = DateTime.UtcNow;
            var family = Family.Create(new(FamilyId), FamilyName.Create("Synthetic documents"), "es", now);
            family.AddMember(MemberId.New(), MemberName.Create("Owner"), MemberRole.Adult, true, null, now, Owner);
            family.AddMember(new(ReaderMember), MemberName.Create("Reader"), MemberRole.Adult, false, null, now, Reader);
            db.Families.Add(family);
            foreach (var id in new[] { Owner, Reader })
            {
                db.AuthUsers.Add(new AuthUser { UserId = id, Email = $"{id:N}@example.invalid", PasswordHash = "TestOnly", CreatedAtUtc = now });
                db.UserFamilyAccesses.Add(new UserFamilyAccess { UserId = id, FamilyId = FamilyId, GrantedAtUtc = now });
            }
            await db.SaveChangesAsync();
        }

        public DomusMindDbContext OpenDb() => new(new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseNpgsql(new NpgsqlConnectionStringBuilder(_admin) { SearchPath = _schema }.ConnectionString).Options);

        public DocumentAccess Access(DomusMindDbContext db) =>
            new(db, new FamilyAuthorizationService(db), new AuthUserRepository(db), Storage);

        private WriteDocument Writer(DomusMindDbContext db)
        {
            var access = Access(db);
            var store = Storage;
            var writeLock = new DocumentWriteLock(db);
            var events = new EventLogWriter(db);
            return new(db, access, writeLock, store, events, TimeProvider.System,
                new IngestDocumentPdf(db, access, writeLock, store, events, TimeProvider.System));
        }

        public async Task<DocumentModel> CreatePdf(byte[] bytes, CancellationToken ct)
        {
            await using var db = OpenDb();
            using var stream = new MemoryStream(bytes);
            return await Writer(db).Handle(new RegisterPdfCommand(FamilyId, Owner, Guid.NewGuid(),
                "Menú sintético del colegio", "Fixture PDF", stream, bytes.Length), ct);
        }

        public async Task<DocumentModel> ReplacePdf(DocumentModel doc, byte[] bytes, CancellationToken ct)
        {
            await using var db = OpenDb();
            using var stream = new MemoryStream(bytes);
            return await Writer(db).Handle(new ReplaceDocumentPdfCommand(FamilyId, Owner, doc.Id, Guid.NewGuid(),
                doc.Version, stream, bytes.Length), ct);
        }

        public async Task<DocumentModel> SetReaders(DocumentModel doc, IReadOnlyList<Guid> readers, CancellationToken ct)
        {
            await using var db = OpenDb();
            return await Writer(db).Handle(new SetDocumentReadersCommand(FamilyId, Owner, doc.Id, doc.Version, readers), ct);
        }

        public async Task<DocumentContentIndexModel> SetIndex(IYakerClient client, SetDocumentContentIndexCommand request, CancellationToken ct)
        {
            await using var db = OpenDb();
            return await new ManageDocumentContentIndex(db, Access(db), Storage, _extractor, new DocumentIndexWriteLock(db), client)
                .Handle(request, ct);
        }

        public async Task<DocumentContentSearchModel> Search(IYakerClient client, SearchDocumentContentQuery request, CancellationToken ct)
        {
            await using var db = OpenDb();
            return await new SearchDocumentContent(db, Access(db), _extractor, client).Handle(request, ct);
        }

        public async Task<string?> SourceRevision(Guid id, CancellationToken ct)
        {
            await using var db = OpenDb();
            return await db.Set<DocumentContentIndex>().Where(row => row.DocumentId == new DocumentId(id))
                .Select(row => row.SourceRevision).SingleOrDefaultAsync(ct);
        }

        private async Task SchemaAsync(string sql)
        {
            await using var conn = new NpgsqlConnection(_admin);
            await conn.OpenAsync();
            await using var command = new NpgsqlCommand(sql, conn);
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await SchemaAsync($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE");
            Directory.Delete(_volume, recursive: true);
        }
    }
}
