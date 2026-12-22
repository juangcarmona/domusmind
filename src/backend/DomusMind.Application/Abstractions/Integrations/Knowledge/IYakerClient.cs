using System.Net;

namespace DomusMind.Application.Abstractions.Integrations.Knowledge;

public interface IYakerClient
{
    Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication,
        CancellationToken cancellationToken = default);

    Task<YakerOperation> GetOperationAsync(Guid operationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit,
        IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken cancellationToken = default);

    /// <summary>Confirms a durable source-wide fence. Unsupported/ambiguous replies are never confirmations.</summary>
    Task<YakerSourceRetirement> RetireSourceAsync(string sourceKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(new YakerSourceRetirement(false));

    Task WithdrawAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Withdraws an exact revision and confirms whether Yaker has durably fenced it,
    /// including when its previous publication admission is unknown.
    /// </summary>
    Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken = default);
}

public sealed record YakerPublication(
    string Revision, string MediaType, string Text, string? Reference, string? ExpectedRevision);

public sealed record YakerOperation(
    Guid Id, string SourceKey, string Revision, string State, string? ActiveRevision, YakerFailure? Failure);

public sealed record YakerFailure(string Code, bool Retryable);

public sealed record YakerSourceRevision(string SourceKey, string Revision);

public sealed record YakerPassage(
    string Text, string SourceKey, string Revision, string? Reference, int StartLine, int EndLine);

public enum YakerSearchMode
{
    Text,
    Semantic,
}

public sealed class YakerRequestException(HttpStatusCode status, string? code, bool retryable, string? requestId = null)
    : HttpRequestException($"Yaker returned HTTP {(int)status}.", null, status)
{
    public string? Code { get; } = code;
    public bool Retryable { get; } = retryable;
    public string? RequestId { get; } = requestId;
}

public sealed record YakerSourceRetirement(bool Confirmed);
