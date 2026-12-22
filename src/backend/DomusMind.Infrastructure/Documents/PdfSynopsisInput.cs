using System.Diagnostics;
using System.Text;
using DomusMind.Application.Features.Documents;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace DomusMind.Infrastructure.Documents;

internal sealed class PdfSynopsisInput : IDocumentSynopsisInput
{
    public async Task<DocumentSynopsisInput> ReadAsync(Stream pdf, CancellationToken ct)
    {
        if (!pdf.CanSeek || pdf.Length > DocumentPilotLimits.PdfBytes) throw TooLarge();
        var text = new StringBuilder();
        var visual = false;
        int pages;
        using (var document = PdfDocument.Open(pdf, new ParsingOptions { UseLenientParsing = false }))
        {
            pages = document.NumberOfPages;
            if (pages is < 1 or > 8) throw TooLarge();
            foreach (var page in document.GetPages())
            {
                ct.ThrowIfCancellationRequested();
                var content = ContentOrderTextExtractor.GetText(page);
                visual |= page.NumberOfImages > 0 || content.Trim().Length < 40;
                text.AppendLine($"[Page {page.Number}]").AppendLine(content);
                if (Encoding.UTF8.GetByteCount(text.ToString()) > 64 * 1024) throw TooLarge();
            }
        }
        if (!visual) return new(text.ToString(), []);
        pdf.Position = 0;
        var directory = Directory.CreateTempSubdirectory("domusmind-synopsis-");
        try
        {
            var path = Path.Combine(directory.FullName, "input.pdf");
            await using (var file = File.Create(path)) await pdf.CopyToAsync(file, ct);
            var images = new List<string>();
            long totalBytes = 0;
            for (var page = 1; page <= pages; page++)
            {
                ct.ThrowIfCancellationRequested();
                var target = Path.Combine(directory.FullName, "page");
                var start = new ProcessStartInfo("pdftoppm")
                    { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var arg in new[] { "-f", page.ToString(System.Globalization.CultureInfo.InvariantCulture), "-l",
                    page.ToString(System.Globalization.CultureInfo.InvariantCulture), "-r", "120", "-scale-to", "960", "-singlefile", "-png", path, target })
                    start.ArgumentList.Add(arg);
                using var process = Process.Start(start) ?? throw new IOException("PDF rendering is unavailable.");
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                var stdout = DrainAsync(process.StandardOutput, timeout.Token);
                var stderr = DrainAsync(process.StandardError, timeout.Token);
                try { await process.WaitForExitAsync(timeout.Token); await Task.WhenAll(stdout, stderr); }
                finally
                {
                    if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(CancellationToken.None); }
                }
                var image = target + ".png";
                if (process.ExitCode != 0 || !File.Exists(image)) throw new IOException("PDF rendering failed.");
                var bytes = new FileInfo(image).Length;
                totalBytes += bytes;
                if (bytes > 1024 * 1024 || totalBytes > 4 * 1024 * 1024) throw TooLarge();
                images.Add(Convert.ToBase64String(await File.ReadAllBytesAsync(image, ct)));
                File.Delete(image);
            }
            return new(null, images);
        }
        catch (System.ComponentModel.Win32Exception) { throw new IOException("PDF rendering is unavailable."); }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task DrainAsync(StreamReader reader, CancellationToken ct)
    {
        var buffer = new char[2048];
        while (await reader.ReadAsync(buffer, ct) != 0) { }
    }
    private static DocumentException TooLarge() => new(413, "document_synopsis_too_large");
}
