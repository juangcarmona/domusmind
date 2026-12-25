using DomusMind.Modules.Documents.Contracts;
using DomusMind.Domain.Documents;

namespace DomusMind.Application.Features.Documents;

internal static class DocumentWriteInputs
{
    internal static void RequireRequestId(Guid id)
    {
        if (id == Guid.Empty) throw new DocumentException(400, "invalid_document_request");
    }

    internal static string RequireText(string? value, int maximum)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > maximum || trimmed.Any(char.IsControl))
            throw new DocumentException(400, "invalid_document_metadata");
        return trimmed;
    }

    internal static void RequireSameCreation(HouseholdDocument existing, string title, string provenance, string? url)
    {
        if (existing.Title != title || existing.Provenance != provenance || existing.ExternalUrl != url)
            throw new DocumentException(409, "document_request_conflict");
    }

    internal static void RequireSamePdf(DocumentRevision revision, IStagedPdf staged)
    {
        if (revision.Digest != staged.Digest || revision.Length != staged.Length)
            throw new DocumentException(409, "document_request_conflict");
    }
}
