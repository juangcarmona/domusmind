using DomusMind.Modules.Documents.Contracts;
using System.Text;
using DomusMind.Application.Features.Documents;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace DomusMind.Modules.Documents;

internal sealed class PdfDocumentTextExtractor : IDocumentTextExtractor
{
    private const int MaxPages = 120;
    private const int MaxTextBytes = 64 * 1024;
    public string Profile => "pdfpig-0.1.16-content-order-v1";

    public ExtractedDocumentText Extract(Stream pdf, CancellationToken ct)
    {
        using var document = PdfDocument.Open(pdf, new ParsingOptions { UseLenientParsing = false });
        if (document.NumberOfPages > MaxPages) throw TooLarge();
        var text = new StringBuilder();
        var linePages = new List<int>();
        var bytes = 0;
        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            var content = ContentOrderTextExtractor.GetText(page).ReplaceLineEndings("\n").Normalize();
            foreach (var line in content.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ct.ThrowIfCancellationRequested();
                bytes += Encoding.UTF8.GetByteCount(line) + (linePages.Count > 0 ? 1 : 0);
                if (bytes > MaxTextBytes) throw TooLarge();
                if (linePages.Count > 0) text.Append('\n');
                text.Append(line);
                linePages.Add(page.Number);
            }
        }

        if (linePages.Count == 0) throw new DocumentException(422, "document_index_no_text");
        return new(text.ToString(), [.. linePages]);
    }

    private static DocumentException TooLarge() => new(413, "document_index_text_too_large");
}
