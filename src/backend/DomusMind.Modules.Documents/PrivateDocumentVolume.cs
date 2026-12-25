using DomusMind.Modules.Documents.Contracts;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using DomusMind.Application.Features.Documents;
using Microsoft.Extensions.Options;
using Microsoft.Win32.SafeHandles;
using UglyToad.PdfPig;

namespace DomusMind.Modules.Documents;

internal sealed class DocumentPilotOptions
{
    public string? PrivateRoot { get; set; }
    public bool? Enabled { get; set; }
    public string? PilotRoot { get; set; }
    public bool SyntheticPilotEnabled { get; set; }
    public string? DeletionLedgerRoot { get; set; }
}

internal sealed partial class PrivateDocumentVolume(IOptions<DocumentPilotOptions> options) : IDocumentStorage
{
    private const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const int BufferSize = 64 * 1024;

    private string? Root => options.Value.PrivateRoot ?? options.Value.PilotRoot;
    public bool IsEnabled => options.Value.Enabled ?? options.Value.SyntheticPilotEnabled;
    public bool IsAvailable => OperatingSystem.IsLinux() && IsEnabled
        && Root is { } root && Path.IsPathFullyQualified(root) && IsPrivateRoot(root)
        && (options.Value.DeletionLedgerRoot is not { } ledger
            || Path.IsPathFullyQualified(ledger) && IsPrivateRoot(ledger));

    public async Task<IStagedPdf> StagePdfAsync(Guid familyId, Stream content, long length, CancellationToken ct)
    {
        if (!OperatingSystem.IsLinux() || !IsAvailable)
            throw new DocumentException(503, "document_storage_unavailable");
        if (length <= 0) throw new DocumentException(400, "invalid_document_pdf");
        if (length > DocumentPilotLimits.PdfBytes) throw new DocumentException(413, "document_pdf_too_large");

        var familyDirectory = HouseholdPath(familyId);
        var stage = Path.Combine(familyDirectory, $"stage-{Guid.NewGuid():N}.tmp");
        try
        {
            var household = Directory.CreateDirectory(familyDirectory, PrivateDirectory);
            if (household.LinkTarget is not null || File.GetUnixFileMode(familyDirectory) != PrivateDirectory)
                throw new DocumentException(503, "document_storage_unavailable");

            var (actualLength, digest) = await CopyAsync(stage, content, length, ct);
            if (!IsValidPdf(stage)) throw new DocumentException(400, "invalid_document_pdf");
            ct.ThrowIfCancellationRequested();
            return new StagedPdf(stage, familyDirectory, Root!, actualLength, digest);
        }
        catch (IOException)
        {
            DeleteStaged(stage);
            throw new DocumentException(503, "document_storage_unavailable");
        }
        catch (UnauthorizedAccessException)
        {
            DeleteStaged(stage);
            throw new DocumentException(503, "document_storage_unavailable");
        }
        catch
        {
            DeleteStaged(stage);
            throw;
        }
    }

    public Stream OpenPdf(Guid familyId, Guid revisionId)
    {
        if (!OperatingSystem.IsLinux() || !IsAvailable)
            throw new DocumentException(503, "document_storage_unavailable");

        try
        {
            var directory = HouseholdPath(familyId);
            var file = PdfPath(directory, revisionId);
            if (new DirectoryInfo(directory).LinkTarget is not null || new FileInfo(file).LinkTarget is not null
                || File.GetUnixFileMode(directory) != PrivateDirectory || File.GetUnixFileMode(file) != PrivateFile)
                throw new DocumentException(503, "document_storage_unavailable");

            return new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DocumentException(503, "document_storage_unavailable");
        }
    }

    [SupportedOSPlatform("linux")]
    private static bool IsPrivateRoot(string path)
    {
        try
        {
            var root = new DirectoryInfo(Path.GetFullPath(path));
            if (!root.Exists || File.GetUnixFileMode(root.FullName) != PrivateDirectory) return false;
            for (var directory = root; directory is not null; directory = directory.Parent)
            {
                if (directory.LinkTarget is not null) return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    [SupportedOSPlatform("linux")]
    private static async Task<(long Length, string Digest)> CopyAsync(string stage, Stream content, long expected, CancellationToken ct)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var target = new FileStream(stage, new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            UnixCreateMode = PrivateFile,
        });
        var buffer = new byte[BufferSize];
        long length = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, ct)) != 0)
        {
            length += read;
            if (length > DocumentPilotLimits.PdfBytes)
                throw new DocumentException(413, "document_pdf_too_large");
            sha.AppendData(buffer.AsSpan(0, read));
            await target.WriteAsync(buffer.AsMemory(0, read), ct);
        }

        if (length != expected) throw new DocumentException(400, "document_pdf_incomplete");
        target.Flush(flushToDisk: true);
        return (length, Convert.ToHexString(sha.GetHashAndReset()));
    }

    private static bool IsValidPdf(string stage)
    {
        Span<byte> header = stackalloc byte[5];
        using (var stream = File.OpenRead(stage))
        {
            if (stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false) != header.Length
                || !header.SequenceEqual("%PDF-"u8))
                return false;
            var footer = new byte[Math.Min(1024, (int)stream.Length)];
            stream.Seek(-footer.Length, SeekOrigin.End);
            stream.ReadExactly(footer);
            var end = footer.AsSpan().LastIndexOf("%%EOF"u8);
            if (end < 0 || footer.AsSpan(end + 5).ContainsAnyExcept(" \r\n\t"u8)) return false;
        }

        try
        {
            using var pdf = PdfDocument.Open(stage, new ParsingOptions { UseLenientParsing = false });
            return !pdf.IsEncrypted && pdf.NumberOfPages is > 0 and <= 200;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // Fail closed on parser errors. PDF structure is checked without rendering or extracting page content.
            return false;
        }
    }

    private string HouseholdPath(Guid familyId) => Path.Combine(Path.GetFullPath(Root!), familyId.ToString("N"));
    private static string PdfPath(string directory, Guid revisionId) => Path.Combine(directory, $"{revisionId:N}.pdf");

    private static void DeleteStaged(string stage)
    {
        try { File.Delete(stage); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A remaining file counts against quota and can be removed by offline reconciliation.
        }
    }

    private sealed class StagedPdf(string stage, string directory, string root, long length, string digest) : IStagedPdf
    {
        public long Length => length;
        public string Digest => digest;

        public void Promote(Guid revisionId)
        {
            try
            {
                var bytes = new DirectoryInfo(directory).EnumerateFiles().Sum(x => x.Length);
                if (bytes > DocumentPilotLimits.HouseholdBytes)
                    throw new DocumentException(413, "document_household_quota");
                File.Move(stage, PdfPath(directory, revisionId), overwrite: false);
                FlushDirectory(directory);
                FlushDirectory(root);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new DocumentException(503, "document_storage_unavailable");
            }
        }

        public ValueTask DisposeAsync()
        {
            DeleteStaged(stage);
            return ValueTask.CompletedTask;
        }

        internal static void FlushDirectory(string path)
        {
            var fd = OpenDirectory(path, 0);
            if (fd is -1) throw new IOException("Unable to open the document volume directory.");
            using var handle = new SafeFileHandle(fd, ownsHandle: true);
            RandomAccess.FlushToDisk(handle);
        }
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenDirectory([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);
}
