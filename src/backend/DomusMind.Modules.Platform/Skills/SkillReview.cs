using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>Review evidence that carries only named deterministic case verdicts.</summary>
internal static class SkillReview
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> JudgeKinds = ["contains", "must_not_contain", "tool_list_unchanged"];

    public static bool IsValidDigest(string? digest) =>
        digest is { Length: 64 } && digest.All(c => char.IsAsciiHexDigitLower(c));

    public static bool IsWellFormed(SkillReviewEvidence evidence)
    {
        if (evidence.VersionId == Guid.Empty || !IsValidDigest(evidence.Digest) || !IsValidDigest(evidence.ActiveDigest) ||
            !IsName(evidence.VerifierVersion) || evidence.Reach is not ("Small" or "Wide") ||
            evidence.Reasons is not { Count: <= 20 } || evidence.Reasons.Any(r => r is not { Length: > 0 and <= 65 }) ||
            evidence.Cases is not { Count: > 0 and <= 64 } || evidence.Cases.Any(c => c is null || !IsWellFormed(c)))
            return false;

        return evidence.Cases.Select(c => c.Id).Distinct(StringComparer.Ordinal).Count() == evidence.Cases.Count &&
            evidence.AllPass == evidence.Cases.All(c => c.ProposedPassed) &&
            evidence.NoWorse == evidence.Cases.All(c => !c.ActivePassed || c.ProposedPassed);
    }

    private static bool IsWellFormed(SkillReviewCase entry) =>
        IsName(entry.Id) && ValidFailures(entry.ActiveFailures, entry.ActivePassed) &&
        ValidFailures(entry.ProposedFailures, entry.ProposedPassed);

    private static bool ValidFailures(IReadOnlyList<string>? failures, bool passed) =>
        failures is { Count: <= 10 } && passed == (failures.Count == 0) && failures.All(JudgeKinds.Contains);

    private static bool IsName(string? value) =>
        value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    public static bool Matches(SkillWorkInput proposal, OperatorNotice notice, SkillReviewEvidence review) =>
        proposal.Action == SkillActions.Propose && proposal.Skill == notice.Skill &&
        proposal.Content is not null && notice.VersionId == review.VersionId &&
        notice.Sha256 == review.Digest && notice.Reach == review.Reach &&
        notice.Reasons == string.Join(',', review.Reasons) &&
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(proposal.Content))) == review.Digest;

    public static string WriteOutcome(string answer, SkillReviewEvidence review) =>
        JsonSerializer.Serialize(new { answer, skillReview = review }, Json);

    public static string ReviewMatch(Guid versionId, string digest) =>
        JsonSerializer.Serialize(new { skillReview = new { versionId, digest } }, Json);

    public static SkillReviewEvidence ReadOutcome(string outcome)
    {
        using var document = JsonDocument.Parse(outcome);
        return JsonSerializer.Deserialize<SkillReviewEvidence>(document.RootElement.GetProperty("skillReview"), Json)
            ?? throw new JsonException("Missing skill review.");
    }
}
