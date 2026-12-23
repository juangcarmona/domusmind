namespace DomusMind.Application.Abstractions.Integrations.Herd;

public interface IHerdFamilySynthesisClient
{
    /// <summary>
    /// Sends an already-authorized projection for an explicit specialist question. A null result
    /// leaves delivery to the caller's independent direct read. The caller revalidates authority
    /// before using any returned evidence.
    /// </summary>
    Task<HerdFamilySynthesisResult?> SynthesizeAsync(HerdFamilySynthesisInput input, CancellationToken ct = default);
}

public enum HerdFamilyOperation
{
    Agenda,
    Lists,
}

public sealed record HerdFamilyEvidenceRow(string Title, TimeOnly? Time = null, string? Parent = null, bool? Checked = null);

public sealed record HerdFamilySynthesisInput(Guid HouseholdId, Guid AudienceId, HerdFamilyOperation Operation,
    DateOnly? Date, string? TimeZone, string Question, IReadOnlyList<HerdFamilyEvidenceRow> Rows,
    bool Incomplete = false, Guid? RequestId = null);

public sealed record HerdFamilySynthesisResult(string Protocol, Guid RequestId, string Producer, string Source,
    string Status, string ExecutionId, string Model, string Text);
