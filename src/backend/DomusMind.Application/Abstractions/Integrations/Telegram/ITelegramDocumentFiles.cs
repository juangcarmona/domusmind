namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramDocumentFiles
{
    bool ImportsEnabled { get; }

    Task<TelegramDocumentDownload> OpenAsync(long botId, string fileId, long length, CancellationToken ct);
}

public sealed class TelegramDocumentDownload(Stream content, IDisposable? response = null) : IAsyncDisposable
{
    public Stream Content { get; } = content;

    public async ValueTask DisposeAsync()
    {
        try { await Content.DisposeAsync(); }
        finally { response?.Dispose(); }
    }
}
