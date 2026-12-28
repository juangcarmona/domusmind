using System.Runtime.CompilerServices;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Infrastructure.Documents;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Documents;

// The Documents context on the connection of a core context, as the host registers it, so both see one transaction.
internal static class DocumentTestContexts
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, DocumentsDbContext> Contexts = new();

    internal static DocumentsDbContext Docs(this DomusMindDbContext core) => Contexts.GetValue(core, context =>
        new DocumentsDbContext(new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseNpgsql(context.Database.GetDbConnection(), npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", DocumentsDbContext.Schema)).Options));

    internal static IDocumentWriteLock DocLock(this DomusMindDbContext core) =>
        new DomusMind.Infrastructure.Documents.DocumentWriteLock(core, core.Docs());

    internal static IEventLogWriter DocEvents(this DomusMindDbContext core) =>
        new EventLogWriter(core, null, [new DocumentsEventCommitParticipant(core.Docs())]);

    internal static IDocumentFamilyMembers Members(this DomusMindDbContext core) => new DomusMind.Modules.Family.DocumentFamilyMembers(core.FamilyContext);

    internal static DocumentAccess DocAccess(this DomusMindDbContext core, IDocumentStorage storage,
        DocumentRemovalState? removals = null) =>
        new(core.Docs(), new DomusMind.Infrastructure.Auth.FamilyAuthorizationService(core),
            new DomusMind.Infrastructure.Auth.AuthUserRepository(core), storage, core.Members(), removals ?? new DocumentRemovalState(open: true));
}

// The six document write use cases behind one test entry point, built from the same parts the host registers.
internal sealed class DocumentWriter(DomusMindDbContext core, DocumentAccess access, IDocumentWriteLock writeLock,
    IDocumentStorage storage, IEventLogWriter events, TimeProvider time, DocumentRestrictions restrictions)
{
    private readonly DocumentsDbContext _docs = core.Docs();

    private DocumentWrites Writes => new(_docs, access, storage, events);

    private IngestDocumentPdf Ingest => new(_docs, access, writeLock, storage, events, time);

    public Task<DocumentModel> Handle(RegisterDocumentPdf.Command command, CancellationToken ct) =>
        new RegisterDocumentPdf.Handler(Ingest).Handle(command, ct);

    public Task<DocumentModel> Handle(RegisterDocumentReference.Command command, CancellationToken ct) =>
        new RegisterDocumentReference.Handler(_docs, access, writeLock, time, Writes).Handle(command, ct);

    public Task<DocumentModel> Handle(ReplaceDocumentPdf.Command command, CancellationToken ct) =>
        new ReplaceDocumentPdf.Handler(_docs, access, writeLock, storage, time, Writes).Handle(command, ct);

    public Task<DocumentModel> Handle(SetDocumentReaders.Command command, CancellationToken ct) =>
        new SetDocumentReaders.Handler(access, writeLock, storage, time, Writes, restrictions).Handle(command, ct);

    public Task<DocumentModel> Handle(SetDocumentAsset.Command command, CancellationToken ct) =>
        new SetDocumentAsset.Handler(access, writeLock, time,
            DomusMind.Infrastructure.Tests.HouseholdAssets.AssetReaderForTests.Create(core), Writes).Handle(command, ct);

    public Task<DocumentModel> Handle(RevokeDocumentTelegramSearch.Command command, CancellationToken ct) =>
        new RevokeDocumentTelegramSearch.Handler(access, writeLock, storage, time, Writes, restrictions).Handle(command, ct);
}
