using System.Buffers.Binary;
using DomusMind.Modules.Documents.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal sealed class DocumentIndexWriteLock(DocumentsDbContext db) : IDocumentIndexWriteLock
{
    // Serializes Yaker writes across backend processes. The separate key space means
    // grant changes and original downloads never wait for the Yaker connection.
    private const int NamespaceKey = 1212436293;

    public async Task<IAsyncDisposable> AcquireAsync(Guid documentId, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        var key = BinaryPrimitives.ReadInt32LittleEndian(documentId.ToByteArray());
        var serialization = new DocumentSerialization(db, key);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_lock({NamespaceKey}, {key})", ct);
            return serialization;
        }
        catch
        {
            await serialization.DisposeAsync();
            throw;
        }
    }

    private sealed class DocumentSerialization(DocumentsDbContext db, int key) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_unlock({NamespaceKey}, {key})");
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }
}
