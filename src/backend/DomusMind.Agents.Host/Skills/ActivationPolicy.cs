namespace DomusMind.Agents.Host.Skills;

/// <summary>What the policy decided for one evaluated version.</summary>
internal enum ActivationDecision { Reject, Wait, Activate }

/// <summary>
/// The activation policy (ADR-0022 decision 9, BR-SKILL-ACTIVATION). A version with no evaluation or a failing case is rejected. A
/// small version that does no worse on every case is activated only when the operator's switch is on. Every other valid version that
/// passes its cases waits for a person. This is code: it changes only through a pull request and never at runtime.
/// </summary>
internal static class ActivationPolicy
{
    public static ActivationDecision Decide(SkillEvaluationView? evaluation, bool autoActivationOn)
    {
        if (evaluation is null || !evaluation.AllPass) return ActivationDecision.Reject;
        return autoActivationOn && evaluation.Reach == ReachLevel.Small && evaluation.NoWorse
            ? ActivationDecision.Activate
            : ActivationDecision.Wait;
    }
}
