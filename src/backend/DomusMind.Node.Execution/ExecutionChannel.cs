using System.Buffers.Binary;

namespace DomusMind.Node.Execution;

/// <summary>One reader and serialized writers on a private duplex stream. An incomplete frame poisons the connection.</summary>
public sealed class ExecutionChannel : IAsyncDisposable
{
    public const int MaximumFrameBytes = 524288;
    private readonly Stream _stream;
    private readonly SemaphoreSlim _writer = new(1, 1);
    private int _reading;
    private int _broken;

    public ExecutionChannel(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        _stream = stream;
    }

    public async Task<byte[]?> ReadAsync(CancellationToken ct)
    {
        EnsureOpen();
        if (Interlocked.Exchange(ref _reading, 1) != 0) throw new InvalidOperationException("Only one execution channel reader is allowed.");
        try
        {
            var header = new byte[4];
            if (await _stream.ReadAsync(header.AsMemory(0, 1), ct) == 0) return null;
            await _stream.ReadExactlyAsync(header.AsMemory(1), ct);
            var length = BinaryPrimitives.ReadInt32LittleEndian(header);
            if (length is < 1 or > MaximumFrameBytes) throw new InvalidDataException("Execution frame exceeds its bound.");
            var bytes = new byte[length];
            await _stream.ReadExactlyAsync(bytes, ct);
            return bytes;
        }
        catch
        {
            Abort();
            throw;
        }
        finally
        {
            Volatile.Write(ref _reading, 0);
        }
    }

    public async Task WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken ct)
    {
        if (bytes.Length is < 1 or > MaximumFrameBytes) throw new ArgumentOutOfRangeException(nameof(bytes));
        EnsureOpen();
        await _writer.WaitAsync(ct);
        try
        {
            EnsureOpen();
            var header = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);
            await _stream.WriteAsync(header, ct);
            await _stream.WriteAsync(bytes, ct);
            await _stream.FlushAsync(ct);
        }
        catch
        {
            Abort();
            throw;
        }
        finally
        {
            _writer.Release();
        }
    }

    private void EnsureOpen()
    {
        if (Volatile.Read(ref _broken) != 0) throw new IOException("Execution channel is closed.");
    }

    private void Abort()
    {
        Interlocked.Exchange(ref _broken, 1);
        _stream.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        Interlocked.Exchange(ref _broken, 1);
        await _stream.DisposeAsync();
    }
}
