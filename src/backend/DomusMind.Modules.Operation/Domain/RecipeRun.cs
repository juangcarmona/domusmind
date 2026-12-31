namespace DomusMind.Modules.Operation.Domain;

/// <summary>One plan or one run of a recipe, kept for 90 days. Its report is the observation of its request.</summary>
internal sealed class RecipeRun
{
    public Guid Id { get; set; }
    public Guid? ApprovalId { get; set; }
    public Guid NodeId { get; set; }
    public string Folder { get; set; } = string.Empty;
    public string Digest { get; set; } = string.Empty;
    public bool Applies { get; set; }

    /// <summary>The scheduled moment, or null when the operator asked. One approval has one run for each moment.</summary>
    public DateTimeOffset? DueAt { get; set; }
    public Guid? RequestId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? Outcome { get; set; }
    public string? Reason { get; set; }
    public int Changed { get; set; }
    public int Kept { get; set; }
    public int Failed { get; set; }

    /// <summary>When the operator was told, or when there was nothing to tell.</summary>
    public DateTimeOffset? NotifiedAt { get; set; }
}

internal static class RecipeOutcomes
{
    public const string Succeeded = "Succeeded";
    public const string Refused = "Refused";
    public const string Failed = "Failed";
    public const string Unknown = "Unknown";

    /// <summary>It never started: the machine or the core was not there, or the approval ended or stopped first.</summary>
    public const string Missed = "Missed";
}
