namespace DomusMind.Agents.Contracts;

/// <summary>One confirmed preparation, distinct from diagnosis and family work. No admission is enabled by defining it.</summary>
public static class RepositoryPreparationWork
{
    public const string Kind = "operator-repository-preparation";
    public const string Tool = "prepare_repository";
}

public sealed record RepositoryPreparationProgress(string Status, Guid? ExecutionId);
