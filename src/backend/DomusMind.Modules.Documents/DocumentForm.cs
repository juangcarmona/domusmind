using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace DomusMind.Modules.Documents;

// The multipart fields of the PDF endpoints, read with the same form limits the former controllers declared.
internal sealed record DocumentForm(Guid RequestId, string Title, string Provenance, IFormFile Pdf,
    long ExpectedVersion, bool AllowContentSearch, bool FamilyDocument)
{
    internal sealed record Upload(Guid RequestId, string Title, string Provenance, IFormFile Pdf,
        bool AllowContentSearch = false, bool FamilyDocument = true);

    internal sealed record Replace(Guid RequestId, long ExpectedVersion, IFormFile Pdf);

    internal sealed class Invalid : Exception;

    internal static async Task<DocumentForm> ReadAsync(HttpContext http, int valueCountLimit, CancellationToken ct, bool requireVersion = false)
    {
        http.Features.Set<IFormFeature>(new FormFeature(http.Request, new FormOptions
        {
            MultipartBodyLengthLimit = DocumentPilotLimits.RequestBytes,
            ValueCountLimit = valueCountLimit,
        }));
        IFormCollection form;
        try { form = await http.Request.ReadFormAsync(ct); }
        catch (Exception error) when (error is InvalidDataException or BadHttpRequestException) { throw new Invalid(); }

        var pdf = form.Files.GetFile("Pdf") ?? throw new Invalid();
        if (!Guid.TryParse(form["RequestId"], out var requestId)) throw new Invalid();
        var expected = 0L;
        if (!long.TryParse(form["ExpectedVersion"], out expected) && requireVersion) throw new Invalid();
        return new(requestId, form["Title"].ToString(), form["Provenance"].ToString(), pdf, expected,
            Flag(form, "AllowContentSearch", false), Flag(form, "FamilyDocument", true));
    }

    private static bool Flag(IFormCollection form, string name, bool fallback) =>
        form.TryGetValue(name, out var value) && bool.TryParse(value.ToString(), out var parsed) ? parsed : fallback;
}
