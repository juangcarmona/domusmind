using System.Globalization;
using System.Runtime.Versioning;
using System.Text.Json;

namespace DomusMind.Node.Execution;

/// <summary>One exclusive local writer, a launch intent and a bounded durable outbox. Never mounted into the CLI.</summary>
[SupportedOSPlatform("linux")]
public sealed class ExecutionJournal : IDisposable
{
    public const int MaximumReceipts = 128;
    private const int MaximumRecordBytes = 1024;
    private readonly string _directory;
    private readonly Guid _executionId;
    private readonly FileStream _lock;
    private bool _disposed;
    private bool _uncertainWrite;

    private ExecutionJournal(string directory, Guid executionId, FileStream exclusiveLock)
    {
        _directory = directory;
        _executionId = executionId;
        _lock = exclusiveLock;
    }

    public static ExecutionJournal Open(string root, Guid executionId)
    {
        if (executionId == Guid.Empty)
        {
            throw new ArgumentException("Execution identity is required.", nameof(executionId));
        }

        ExecutionDirectory.EnsurePrivate(root);
        var directory = Path.Combine(root, executionId.ToString("N"));
        ExecutionDirectory.EnsurePrivate(directory);
        ExecutionDirectory.Flush(root);
        var lockPath = Path.Combine(directory, "writer.lock");
        if (File.Exists(lockPath) && (File.GetAttributes(lockPath) & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException("Execution lock cannot be a symbolic link.");
        }

        return new ExecutionJournal(directory, executionId, ExecutionDirectory.Create(lockPath, FileMode.OpenOrCreate));
    }

    /// <summary>True only for a newly persisted intent. An incomplete or different existing intent still returns false.</summary>
    public bool Reserve(string specificationDigest, long generation)
    {
        CheckWritable();
        if (generation < 1 || specificationDigest.Length != 64 || specificationDigest.Any(c => !char.IsAsciiHexDigit(c)))
        {
            throw new ArgumentException("A specification digest and positive generation are required.");
        }

        var path = Path.Combine(_directory, "intent.json");
        if (Path.Exists(path))
        {
            return false;
        }

        if (ReadReceipts().Count != 0)
        {
            throw new IOException("An outbox without its intent requires reconciliation.");
        }

        Persist(path, JsonSerializer.SerializeToUtf8Bytes(
            new ExecutionIntent(_executionId, specificationDigest, generation), ExecutionJournalJson.Default.ExecutionIntent));
        return true;
    }

    public ExecutionIntent? ReadIntent()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = Path.Combine(_directory, "intent.json");
        if (!Path.Exists(path))
        {
            return null;
        }

        var intent = JsonSerializer.Deserialize(ReadBounded(path), ExecutionJournalJson.Default.ExecutionIntent);
        return intent is not null && intent.ExecutionId == _executionId && intent.Generation > 0
            && intent.SpecificationDigest is { Length: 64 } digest && digest.All(char.IsAsciiHexDigit)
            ? intent : throw new IOException("Execution intent requires reconciliation.");
    }

    public IReadOnlyList<ExecutionReceipt> ReadReceipts()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var receipts = new List<ExecutionReceipt>();
        foreach (var path in Directory.EnumerateFileSystemEntries(_directory).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (name is "writer.lock" or "intent.json" or "ack.json")
            {
                continue;
            }

            if (receipts.Count == MaximumReceipts || name != Name(receipts.Count + 1))
            {
                throw new IOException("Execution outbox requires reconciliation.");
            }

            var receipt = JsonSerializer.Deserialize(ReadBounded(path), ExecutionJournalJson.Default.ExecutionReceipt);
            if (receipt is null || receipt.Sequence != receipts.Count + 1 || receipt.Generation < 1
                || !Enum.IsDefined(receipt.Stage))
            {
                throw new IOException("Execution receipt requires reconciliation.");
            }

            receipts.Add(receipt);
        }

        return receipts;
    }

    public ExecutionReceipt Append(long generation, ExecutionStage stage, DateTimeOffset observedAt, bool processStopped = false)
    {
        CheckWritable();
        var intent = ReadIntent() ?? throw new InvalidOperationException("Reserve before recording progress.");
        var receipts = ReadReceipts();
        if (generation < intent.Generation || generation < (receipts.LastOrDefault()?.Generation ?? intent.Generation)
            || !Enum.IsDefined(stage) || receipts.Count >= MaximumReceipts)
        {
            throw new InvalidOperationException("Execution generation, stage or outbox capacity refuses this receipt.");
        }

        var receipt = new ExecutionReceipt(receipts.Count + 1, generation, stage, observedAt, processStopped);
        Persist(Path.Combine(_directory, Name(receipt.Sequence)),
            JsonSerializer.SerializeToUtf8Bytes(receipt, ExecutionJournalJson.Default.ExecutionReceipt), atomic: true);
        return receipt;
    }

    public long ReadAcknowledged()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var path = Path.Combine(_directory, "ack.json");
        var sequence = Path.Exists(path) ? JsonSerializer.Deserialize(ReadBounded(path), ExecutionJournalJson.Default.Int64) : 0;
        return sequence >= 0 && sequence <= ReadReceipts().Count
            ? sequence : throw new IOException("Execution acknowledgement requires reconciliation.");
    }

    public void Acknowledge(long sequence)
    {
        CheckWritable();
        if (sequence < ReadAcknowledged() || sequence > ReadReceipts().Count)
        {
            throw new InvalidOperationException("Acknowledgements must advance over existing receipts only.");
        }

        Persist(Path.Combine(_directory, "ack.json"),
            JsonSerializer.SerializeToUtf8Bytes(sequence, ExecutionJournalJson.Default.Int64), atomic: true, overwrite: true);
    }

    private void Persist(string path, byte[] bytes, bool atomic = false, bool overwrite = false)
    {
        try
        {
            // Create-new means even an interrupted write leaves a non-relaunchable reservation/sequence.
            var writePath = atomic ? Path.Combine(_directory, "write.tmp") : path;
            using (var stream = ExecutionDirectory.Create(writePath, FileMode.CreateNew))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            if (atomic)
            {
                File.Move(writePath, path, overwrite);
            }

            ExecutionDirectory.Flush(_directory);
        }
        catch
        {
            _uncertainWrite = true;
            throw;
        }
    }

    private static byte[] ReadBounded(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || new FileInfo(path).Length > MaximumRecordBytes)
        {
            throw new IOException("Execution record is not a bounded regular file.");
        }

        return File.ReadAllBytes(path);
    }

    private static string Name(long sequence) => sequence.ToString("D3", CultureInfo.InvariantCulture) + ".json";

    private void CheckWritable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_uncertainWrite)
        {
            throw new IOException("An uncertain write requires reopening and reconciliation.");
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _lock.Dispose();
    }
}
