using DomusMind.Modules.Knowledge.Extraction;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Knowledge.Tests;

/// <summary>PdfPig extraction over a synthetic PDF built in the test (no household content).</summary>
public sealed class PdfTextExtractorTests
{
    private static MemoryStream Pdf(params string[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = builder.AddPage(595, 842);
            page.AddText(text, 12, new UglyToad.PdfPig.Core.PdfPoint(50, 700), font);
        }

        return new MemoryStream(builder.Build());
    }

    [Fact]
    public void Each_page_becomes_a_section_named_by_its_page_number()
    {
        var document = new PdfTextExtractor().Extract(Pdf("The boiler contract renews in March.", "The warranty ends in June."), CancellationToken.None);

        document.Sections.Select(s => s.Place).Should().Equal("page 1", "page 2");
        document.Sections[0].Text.Should().Contain("boiler contract renews in March");
        document.Sections[1].Text.Should().Contain("warranty ends in June");
    }

    [Fact]
    public void A_cancelled_extraction_stops()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var act = () => new PdfTextExtractor().Extract(Pdf("One.", "Two."), cts.Token);

        act.Should().Throw<OperationCanceledException>();
    }

    [Fact]
    public void Bytes_that_are_not_a_pdf_fail_with_an_extraction_error()
    {
        var act = () => new PdfTextExtractor().Extract(new MemoryStream("this is not a pdf"u8.ToArray()), CancellationToken.None);

        act.Should().Throw<DocumentExtractionException>();
    }
}
