using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Validation;

namespace DomusMind.Modules.Platform.Skills;

internal static class SkillProposalValidation
{
    public static ValidationResult Validate(ProposeSkillVersionRequest proposal)
    {
        var errors = new List<string>();
        if (!SkillFormatNames.All.Contains(proposal.Format)) errors.Add("skill.format_unknown");
        if (string.IsNullOrWhiteSpace(proposal.Content)) errors.Add("skill.content_required");
        else if (proposal.Content.Length > SkillProposalLimits.MaxContentChars) errors.Add("skill.content_too_long");
        if (string.IsNullOrWhiteSpace(proposal.Summary)) errors.Add("skill.summary_required");
        else if (proposal.Summary.Length > SkillProposalLimits.MaxSummaryChars) errors.Add("skill.summary_too_long");
        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure([.. errors]);
    }
}
