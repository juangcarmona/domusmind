namespace DomusMind.Agents.Host.Skills;

/// <summary>What the policy decided for one evaluated version.</summary>
internal enum ActivationDecision { Reject, Wait, Activate }

/// <summary>The activation policy (ADR-0022 decision 9, BR-SKILL-ACTIVATION). It changes only through a pull request.</summary>
internal static class ActivationPolicy
{
    public static ActivationDecision Decide(SkillEvaluationView? evaluation, bool autoActivationOn) =>
        throw new NotImplementedException();
}
