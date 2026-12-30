namespace DomusMind.Modules.Operation.Contracts;

public sealed record NewRepositoryPreparation(Guid RequestId, Guid Revision, string Text);
public sealed record ConfirmRepositoryPreparation(string SpecificationDigest);

/// <summary>Explicit API preview. It contains no host paths, executable arguments, credential or source body.</summary>
public sealed record RepositoryPreparationScope(Guid NodeId, string NodeName, Guid ProfileRevision, Guid WorkspaceId,
    string RepositoryFullName, long RepositoryId, string BaseRevision, string SourceSha256, string PolicySha256, string RuntimeSha256,
    string CapabilitySha256, string EngineVersion, string EngineSha256, string ModelName, string TestRecipeId,
    string TestRecipeSha256, string TestCommand, string[] AllowedPaths, int RuntimeSeconds, long WorkspaceBytes, int WorkspaceInodes,
    int ModelCallsLimit, int TokensLimit, string Question);

public sealed record RepositoryPreparationPreview(Guid Id, string SpecificationDigest, DateTimeOffset ExpiresAt,
    RepositoryPreparationScope Scope, bool Confirmed, Guid? RootWorkId);

public sealed record RepositoryPreparationAccepted(Guid Id, Guid RootWorkId);
