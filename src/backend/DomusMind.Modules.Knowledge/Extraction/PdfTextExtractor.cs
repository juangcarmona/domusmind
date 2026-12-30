using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>Reads the text of each page of a PDF with PdfPig (ADR-0021 decision 8). A page without text yields no section; there is no OCR here.</summary>
internal sealed class PdfTextExtractor : IDocumentTextExtractor
{
    public ExtractedDocument Extract(Stream content, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using var pdf = PdfDocument.Open(content);
            var sections = new List<ExtractedSection>();
            var missingPages = new List<int>();
            foreach (var page in pdf.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var text = ContentOrderTextExtractor.GetText(page);
                if (string.IsNullOrWhiteSpace(text)) missingPages.Add(page.Number);
                else sections.Add(new ExtractedSection($"page {page.Number}", text.Trim()));
            }

            return new ExtractedDocument(sections, [.. missingPages]);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new DocumentExtractionException("The document could not be read as a PDF.", exception);
        }
    }
}
