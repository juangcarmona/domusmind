using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Documents;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramBotApi : ITelegramDocumentFiles
{
    public bool ImportsEnabled => Enabled && options.CurrentValue.DocumentImportEnabled;

    public async Task<TelegramDocumentDownload> OpenAsync(long botId, string fileId, long length, CancellationToken ct)
    {
        if (!ImportsEnabled || length <= 0 || length > DocumentPilotLimits.PdfBytes)
            throw new TelegramTransportUnavailableException();

        try
        {
            var token = await ReadConfiguredTokenAsync(ct);
            if (!token.StartsWith(TelegramNumber(botId) + ":", StringComparison.Ordinal))
                throw new TelegramTransportUnavailableException();
            var result = await CallAsync("getFile", new { file_id = fileId }, ct, token);
            if (!result.TryGetProperty("file_path", out var pathJson) || pathJson.ValueKind != JsonValueKind.String
                || pathJson.GetString() is not { } path || path.Length is < 1 or > 512 || !IsTelegramFilePath(path)
                || (result.TryGetProperty("file_size", out var size) && (!size.TryGetInt64(out var bytes) || bytes != length)))
                throw new TelegramTransportUnavailableException();

            using var request = new HttpRequestMessage(HttpMethod.Get,
                new Uri($"https://api.telegram.org/file/bot{token}/{path}"));
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            try
            {
                if (!response.IsSuccessStatusCode
                    || response.Content.Headers.ContentLength is { } reportedLength && reportedLength != length)
                    throw new TelegramTransportUnavailableException();
                return new TelegramDocumentDownload(await response.Content.ReadAsStreamAsync(ct), response);
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
            or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException or ArgumentException)
        {
            throw new TelegramTransportUnavailableException();
        }
    }

    private static bool IsTelegramFilePath(string path) => path.Split('/').All(segment =>
        segment is not ("" or "." or "..") && segment.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'));
}
