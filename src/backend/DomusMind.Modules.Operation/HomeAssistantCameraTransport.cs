using System.Net;
using System.Net.Http.Headers;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed record HomeCameraImage(byte[] Content, string ContentType);

internal sealed partial class HomeAssistantReadTransport
{
    internal const int MaxCameraBytes = 2 * 1024 * 1024;

    internal static bool IsCameraEntity(string? entityId) =>
        entityId is not null && entityId.StartsWith("camera.", StringComparison.Ordinal) && IsEntityId(entityId);

    internal async Task<HomeCameraImage?> ReadSnapshotAsync(Guid connectionId, string entityId, CancellationToken cancellationToken)
    {
        if (!IsCameraEntity(entityId)) return null;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            using var request = await CreateRequestAsync(connectionId, HttpMethod.Get, "/api/camera_proxy/" + entityId, timeout.Token);
            if (request is null) return null;
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("image/jpeg"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("image/png"));
            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode != HttpStatusCode.OK) return null;

            var type = response.Content.Headers.ContentType?.MediaType;
            if (type is not ("image/jpeg" or "image/png")) return null;

            await response.Content.LoadIntoBufferAsync(MaxCameraBytes, timeout.Token);
            var bytes = await response.Content.ReadAsByteArrayAsync(timeout.Token);
            if (!MatchesImageType(type, bytes)) return null;
            return new HomeCameraImage(bytes, type);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // HTTP and file errors can contain private addresses and paths.
            return null;
        }
    }

    private static bool MatchesImageType(string type, ReadOnlySpan<byte> bytes) =>
        type == "image/png" ? bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            : bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff });
}
