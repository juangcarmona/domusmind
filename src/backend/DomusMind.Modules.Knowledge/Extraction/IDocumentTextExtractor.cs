namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>Text of one page or section and the place it is named by.</summary>
internal sealed record ExtractedSection(string Place, string Text);

internal sealed record ExtractedDocument(IReadOnlyList<ExtractedSection> Sections, int[]? MissingPages = null);

/// <summary>Turns document bytes into text. PdfPig first; Office and OCR extractors join behind the same interface (ADR-0021 decision 8).</summary>
internal interface IDocumentTextExtractor
{
    ExtractedDocument Extract(Stream content, CancellationToken cancellationToken);
}

/// <summary>The bytes are not a document the extractor can read. The work fails without retry.</summary>
internal sealed class DocumentExtractionException(string message, Exception? inner = null) : Exception(message, inner);
