namespace DomusMind.Modules.Operation;

/// <summary>
/// Used until a real Home Assistant transport exists: it never answers, so every read is unknown and nothing is ever sent.
/// The REST adapter, credential custody and address handling are separate work (evidence.md, "Gaps").
/// </summary>
internal sealed class UnreachableHomeAssistant : IHomeReadingAdapter
{
    public Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken) =>
        throw new HttpRequestException("No Home Assistant transport is configured.");
}
