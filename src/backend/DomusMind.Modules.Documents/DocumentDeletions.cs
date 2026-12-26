using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents.Contracts;

namespace DomusMind.Modules.Documents;

internal static class DocumentDeletions
{
    /// <summary>What a deletion withdraws: every file of the document and every source revision its index published.</summary>
    internal static DocumentDeletion Describe(HouseholdDocument document, DocumentContentIndex? index, DateTime now)
    {
        var revisions = new[] { index?.SourceRevision, index?.ActiveSourceRevision }
            .OfType<string>().Where(value => value.Length > 0).Distinct().ToArray();
        return new(document.FamilyId.Value, document.Id.Value, document.Revisions.Select(file => file.Id).ToArray(), revisions, now);
    }
}
