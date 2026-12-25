using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Features.Documents;
using DomusMind.Infrastructure.Documents;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed class PrivateDocumentVolumeTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"domusmind-documents-{Guid.NewGuid():N}");
    private readonly Guid _family = Guid.NewGuid();

    public PrivateDocumentVolumeTests()
    {
        if (OperatingSystem.IsLinux())
            Directory.CreateDirectory(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    [Fact]
    public async Task Valid_pdf_is_promoted_once_and_returns_the_original()
    {
        if (!OperatingSystem.IsLinux()) return;
        var storage = Create();
        var revision = Guid.NewGuid();
        var bytes = PdfBytes();
        await using var staged = await storage.StagePdfAsync(_family, new MemoryStream(bytes), bytes.Length, default);
        staged.Promote(revision);
        await using var actual = storage.OpenPdf(_family, revision);
        using var buffer = new MemoryStream();
        await actual.CopyToAsync(buffer);
        Assert.Equal(bytes, buffer.ToArray());
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite,
            File.GetUnixFileMode(Path.Combine(_root, _family.ToString("N"), $"{revision:N}.pdf")));
        Assert.Empty(Directory.GetFiles(_root, "*.tmp", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("", 0, "invalid_document_pdf")]
    [InlineData("Uploaded as a PDF", 17, "invalid_document_pdf")]
    [InlineData("%PDF-1.6\ninvalid\n%%EOF\n", 23, "invalid_document_pdf")]
    [InlineData("abc", 9, "document_pdf_incomplete")]
    [InlineData("abc", DocumentPilotLimits.PdfBytes + 1, "document_pdf_too_large")]
    public async Task Rejected_bytes_leave_no_stage(string raw, long declaredLength, string code)
    {
        if (!OperatingSystem.IsLinux()) return;
        var storage = Create();
        using var bytes = new MemoryStream(System.Text.Encoding.ASCII.GetBytes(raw));
        var error = await Assert.ThrowsAsync<DocumentException>(() =>
            storage.StagePdfAsync(_family, bytes, declaredLength, default));
        Assert.Equal(code, error.Code);
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Rejects_a_password_protected_synthetic_pdf()
    {
        if (!OperatingSystem.IsLinux()) return;
        var path = Path.Combine(AppContext.BaseDirectory, "Documents", "Fixtures", "encrypted-synthetic.pdf");
        await using var encrypted = File.OpenRead(path);
        var error = await Assert.ThrowsAsync<DocumentException>(() =>
            Create().StagePdfAsync(_family, encrypted, encrypted.Length, default));
        Assert.Equal("invalid_document_pdf", error.Code);
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Interrupting_replacement_discards_stage_and_preserves_original()
    {
        if (!OperatingSystem.IsLinux()) return;
        var storage = Create();
        var original = Guid.NewGuid();
        var bytes = PdfBytes();
        await using (var staged = await storage.StagePdfAsync(_family, new MemoryStream(bytes), bytes.Length, default))
            staged.Promote(original);

        using var interrupted = new InterruptedStream(bytes);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            storage.StagePdfAsync(_family, interrupted, bytes.Length, default));
        await using var stored = storage.OpenPdf(_family, original);
        using var buffer = new MemoryStream();
        await stored.CopyToAsync(buffer);
        Assert.Equal(bytes, buffer.ToArray());
        Assert.Single(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Promoted_orphans_count_against_quota_without_becoming_document_records()
    {
        if (!OperatingSystem.IsLinux()) return;
        var storage = Create();
        var bytes = PdfBytes();
        var revision = Guid.NewGuid();
        await using (var staged = await storage.StagePdfAsync(_family, new MemoryStream(bytes), bytes.Length, default))
        {
            staged.Promote(revision);
            // Simulate database failure after promotion. The storage cannot know the commit outcome.
        }
        var orphan = Path.Combine(_root, _family.ToString("N"), $"{revision:N}.pdf");
        using (var original = File.OpenWrite(orphan)) original.SetLength(DocumentPilotLimits.HouseholdBytes);
        await using (var next = await storage.StagePdfAsync(_family, new MemoryStream(bytes), bytes.Length, default))
        {
            var error = Assert.Throws<DocumentException>(() => next.Promote(Guid.NewGuid()));
            Assert.Equal("document_household_quota", error.Code);
        }
        Assert.Equal(orphan, Assert.Single(Directory.GetFiles(_root, "*", SearchOption.AllDirectories)));
    }

    [Fact]
    public void Volume_with_a_symbolic_link_is_disabled()
    {
        if (!OperatingSystem.IsLinux()) return;
        var link = _root + "-link";
        Directory.CreateSymbolicLink(link, _root);
        try { Assert.False(Create(link).IsAvailable); }
        finally { Directory.Delete(link); }
    }

    private PrivateDocumentVolume Create(string? root = null) =>
        new(Options.Create(new DocumentPilotOptions { SyntheticPilotEnabled = true, PilotRoot = root ?? _root }));

    private static byte[] PdfBytes()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(595, 842);
        return builder.Build();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private sealed class InterruptedStream(byte[] content) : MemoryStream(content)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (Position > 0) return ValueTask.FromException<int>(new OperationCanceledException());
            return base.ReadAsync(buffer[..8], cancellationToken);
        }
    }
}
