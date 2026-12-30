using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task Native_knowledge_only_opens_the_current_admitted_revision_and_preserves_afforded_scope()
    {
        await using var pilot = await Pilot.CreateAsync(MemberRole.Child);
        var ct = CancellationToken.None;
        var pdf = MenuPdf("Menu fixture for the native knowledge index.");
        var document = await pilot.CreatePdf(pdf, ct);
        await using var db = pilot.OpenDb();
        var source = new DocumentKnowledgeSource(db.Docs(), pilot.Access(db), pilot.Storage,
            new UserFamilyAccessReader(db));

        Assert.Empty(await source.PermittedVersionsAsync(new KnowledgeCaller(pilot.Owner), ct));
        Assert.Equal("ready", (await pilot.SetIndex(new QuestionIndex(),
            new SetDocumentContentIndex.Command(pilot.FamilyId, pilot.Owner, document.Id, true), ct)).State);
        var version = Assert.Single(await source.PermittedVersionsAsync(new KnowledgeCaller(pilot.Owner), ct));
        Assert.Equal(document.Id.ToString("D"), version.SourceId);
        Assert.Empty(await source.PermittedVersionsAsync(new KnowledgeCaller(pilot.Reader), ct));
        Assert.Equal(version.Version, await source.CurrentVersionAsync(version.SourceId, ct));
        var citation = Assert.Single(await source.ResolveAsync(new KnowledgeCaller(pilot.Owner), [version], ct));
        Assert.Equal(version, citation.Key);
        Assert.Equal(document.Title, citation.Value.Title);
        Assert.Equal($"/documents/{document.Id:D}?revision=1", citation.Value.RevisionUrl);
        Assert.Empty(await source.ResolveAsync(new KnowledgeCaller(pilot.Reader), [version], ct));
        Assert.Empty(await source.ResolveAsync(new KnowledgeCaller(Guid.NewGuid()), [version], ct));
        await using var opened = await source.OpenAsync(version.SourceId, version.Version, ct);
        Assert.NotNull(opened);
        using var buffer = new MemoryStream();
        await opened.CopyToAsync(buffer, ct);
        Assert.Equal(pdf, buffer.ToArray());

        await pilot.ReplacePdf(document, MenuPdf("A replacement document."), ct);
        Assert.Null(await source.OpenAsync(version.SourceId, version.Version, ct));
        Assert.Empty(await source.ResolveAsync(new KnowledgeCaller(pilot.Owner), [version], ct));
        Assert.DoesNotContain(await source.PermittedVersionsAsync(new KnowledgeCaller(pilot.Owner), ct),
            entry => entry.Version == version.Version);
    }
}
