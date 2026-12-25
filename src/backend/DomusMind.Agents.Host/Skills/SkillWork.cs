using DomusMind.Agents.Contracts;

namespace DomusMind.Agents.Host.Skills;

/// <summary>Where the host tells the operator about a skill version. The implementation calls the core; tests record.</summary>
internal interface ISkillNotices
{
    Task WriteAsync(string workToken, Guid itemId, OperatorNoticeRequest notice, CancellationToken cancellationToken);
}

/// <summary>
/// Applies skill proposals and decisions that arrived as work (ADR-0022 decision 9, BR-SKILL-ACTIVATION) and returns the outcome word the
/// item completes with. A proposal is stored inactive, verified by a verifier other than its proposer and then settled by the
/// <see cref="ActivationPolicy"/>. A decision is applied only after the exact version, digest, state and evaluation are read again, and only
/// when a person made it: an agent or the verifier never approves. Nothing here reads a skill text as an instruction.
/// </summary>
internal sealed class SkillWork(SkillStore store, SkillVerifier verifier, ISkillNotices notices)
{
    internal static readonly Actor VerifierActor = new(SkillActorKinds.Verifier, "skill-verifier");

    public Task<string> HandleAsync(string kind, SkillWorkInput input, string workToken, Guid itemId, CancellationToken cancellationToken) =>
        (kind, input.Action) switch
        {
            (SkillWorkKinds.Proposal, SkillActions.Propose) => ProposeAsync(input, workToken, itemId, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Approve or SkillActions.Reject) => DecideAsync(input, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Rollback) => RollbackAsync(input, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Check) => CheckAsync(input, workToken, itemId, cancellationToken),
            _ => Task.FromResult(Refused("action_not_allowed")),
        };

    private async Task<string> ProposeAsync(SkillWorkInput input, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        var content = input.Content ?? string.Empty;
        // A replay of the same work (the notice could not be written the first time) resumes the version it stored instead of storing another.
        var version = await store.FindOpenAsync(input.Skill, SkillStore.DigestOf(content), cancellationToken);
        if (version is null)
        {
            var stored = await store.ProposeAsync(
                input.Skill, input.Format ?? string.Empty, content, input.Summary ?? string.Empty, new Actor(input.ActorKind, input.ActorId), cancellationToken);
            if (!stored.Stored) return Refused(stored.Refusal!);
            version = stored.Version!;
        }

        if (version.State is SkillStates.Waiting or SkillStates.Active)
            return await ResumeAsync(version, workToken, itemId, cancellationToken);

        SkillEvaluationView evaluation;
        try
        {
            var evaluated = await verifier.EvaluateAsync(version.Id, version.Sha256, VerifierActor, cancellationToken);
            if (evaluated.Evaluation is not { } stored) return SkillWorkOutcomes.Unverified;
            evaluation = stored;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The verifier model could not run: the version stays proposed and nothing is activated.
            return SkillWorkOutcomes.Unverified;
        }

        try
        {
            switch (ActivationPolicy.Decide(evaluation, input.AutoActivation))
            {
                case ActivationDecision.Reject:
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Rejected, VerifierActor, cancellationToken);
                    return SkillWorkOutcomes.Rejected;
                case ActivationDecision.Activate:
                    if (await IsStaleAsync(evaluation, version.Skill, cancellationToken)) return Refused("stale");
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Active, VerifierActor, cancellationToken);
                    await notices.WriteAsync(workToken, itemId, NoticeFor(OperatorNoticeKinds.SkillAutoActivated, version, evaluation), cancellationToken);
                    return SkillWorkOutcomes.Activated;
                default:
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Waiting, VerifierActor, cancellationToken);
                    return await WaitAsync(version, evaluation, workToken, itemId, cancellationToken);
            }
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }
    }

    /// <summary>The version was already settled by an earlier try of this work; only its notice may be missing, and a notice is written once.</summary>
    private async Task<string> ResumeAsync(SkillVersionView version, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        if (await EvaluationOfAsync(version, cancellationToken) is not { } evaluation) return SkillWorkOutcomes.Unverified;
        var active = version.State == SkillStates.Active;
        await notices.WriteAsync(workToken, itemId,
            NoticeFor(active ? OperatorNoticeKinds.SkillAutoActivated : OperatorNoticeKinds.SkillWaiting, version, evaluation), cancellationToken);
        return active ? SkillWorkOutcomes.Activated : SkillWorkOutcomes.Waiting;
    }

    private async Task<string> WaitAsync(SkillVersionView version, SkillEvaluationView evaluation, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        await notices.WriteAsync(workToken, itemId, NoticeFor(OperatorNoticeKinds.SkillWaiting, version, evaluation), cancellationToken);
        return SkillWorkOutcomes.Waiting;
    }

    private async Task<string> DecideAsync(SkillWorkInput input, CancellationToken cancellationToken)
    {
        if (input.ActorKind is not (SkillActorKinds.Operator or SkillActorKinds.Manager)) return Refused("actor_not_allowed");
        if (input.VersionId is not { } versionId || string.IsNullOrEmpty(input.Digest)) return Refused("invalid_input");

        var version = await store.GetVersionAsync(versionId, cancellationToken);
        if (version is null || !string.Equals(version.Skill, input.Skill, StringComparison.Ordinal)) return Refused(SkillTransitionCodes.UnknownVersion);
        if (!string.Equals(version.Sha256, input.Digest, StringComparison.Ordinal)) return Refused(SkillTransitionCodes.DigestMismatch);
        if (version.State is not (SkillStates.Proposed or SkillStates.Waiting)) return Refused(SkillTransitionCodes.IllegalMove);

        var actor = new Actor(input.ActorKind, input.ActorId);
        try
        {
            if (input.Action == SkillActions.Reject)
            {
                await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Rejected, actor, cancellationToken);
                return SkillWorkOutcomes.Applied;
            }

            var evaluation = await EvaluationOfAsync(version, cancellationToken);
            if (evaluation is null) return Refused("not_evaluated");
            if (ActivationPolicy.Decide(evaluation, autoActivationOn: false) == ActivationDecision.Reject) return Refused("not_passing");
            if (await IsStaleAsync(evaluation, version.Skill, cancellationToken)) return Refused("stale");
            await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Active, actor, cancellationToken);
            return SkillWorkOutcomes.Applied;
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }
    }

    /// <summary>
    /// The operator makes an earlier stored version active again. The version, digest and state are read again; only a retired version
    /// earlier than the active one qualifies, so a rollback never moves forward. Content, tool grants and budgets are not touched.
    /// </summary>
    private async Task<string> RollbackAsync(SkillWorkInput input, CancellationToken cancellationToken)
    {
        if (input.ActorKind != SkillActorKinds.Operator) return Refused("actor_not_allowed");
        var read = await ReadVersionAsync(input, cancellationToken);
        if (read.Refusal is not null) return read.Refusal;
        var target = read.Version!;
        if (target.State == SkillStates.Active) return Refused("not_earlier");
        if (target.State != SkillStates.Retired) return Refused(SkillTransitionCodes.IllegalMove);

        try
        {
            if ((await store.GetActiveAsync(target.Skill, cancellationToken)).Number <= target.Number) return Refused("not_earlier");
            await store.TransitionAsync(target.Id, target.Sha256, SkillStates.Active, new Actor(input.ActorKind, input.ActorId), cancellationToken);
            return SkillWorkOutcomes.Applied;
        }
        catch (SkillUnavailableException)
        {
            return Refused("no_active_version");
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }
    }

    /// <summary>
    /// The post-activation check (BR-SKILL-ACTIVATION): the active version runs the named cases again against the version it replaced.
    /// When a case the earlier version passed now fails, the product returns to the earlier version and tells the operator.
    /// </summary>
    private async Task<string> CheckAsync(SkillWorkInput input, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        if (input.ActorKind != SkillActorKinds.Product) return Refused("actor_not_allowed");
        var read = await ReadVersionAsync(input, cancellationToken);
        if (read.Refusal is not null) return read.Refusal;
        var current = read.Version!;
        if (current.State != SkillStates.Active) return Refused("not_active");
        if (await store.GetPreviousRetiredAsync(current.Skill, current.Number, cancellationToken) is not { } previous) return Refused("no_earlier_version");

        IReadOnlyList<CaseResult> results;
        try
        {
            results = await verifier.CompareAsync(previous, current, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return SkillWorkOutcomes.Unverified;
        }

        if (results.Count == 0) return Refused(EvaluationRefusals.NoCases);
        if (!results.Any(r => r.ActivePassed && !r.ProposedPassed)) return SkillWorkOutcomes.Checked;

        try
        {
            await store.TransitionAsync(previous.Id, previous.Sha256, SkillStates.Active, new Actor(input.ActorKind, input.ActorId), cancellationToken);
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }

        await notices.WriteAsync(workToken, itemId,
            new OperatorNoticeRequest(OperatorNoticeKinds.SkillRolledBack, current.Id, current.Sha256, nameof(ReachLevel.Wide), [SkillWorkReasons.WorseCase]), cancellationToken);
        return SkillWorkOutcomes.RolledBack;
    }

    private async Task<(SkillVersionView? Version, string? Refusal)> ReadVersionAsync(SkillWorkInput input, CancellationToken cancellationToken)
    {
        if (input.VersionId is not { } versionId || string.IsNullOrEmpty(input.Digest)) return (null, Refused("invalid_input"));
        var version = await store.GetVersionAsync(versionId, cancellationToken);
        if (version is null || !string.Equals(version.Skill, input.Skill, StringComparison.Ordinal)) return (null, Refused(SkillTransitionCodes.UnknownVersion));
        if (!string.Equals(version.Sha256, input.Digest, StringComparison.Ordinal)) return (null, Refused(SkillTransitionCodes.DigestMismatch));
        return (version, null);
    }

    private Task<SkillEvaluationView?> EvaluationOfAsync(SkillVersionView version, CancellationToken cancellationToken) =>
        verifier.GetEvaluationAsync(version.Id, version.Sha256, cancellationToken);

    /// <summary>An evaluation is stale when the version it compared with is no longer the active one.</summary>
    private async Task<bool> IsStaleAsync(SkillEvaluationView evaluation, string skill, CancellationToken cancellationToken)
    {
        try
        {
            return (await store.GetActiveAsync(skill, cancellationToken)).Id != evaluation.ActiveVersionId;
        }
        catch (SkillUnavailableException)
        {
            return true;
        }
    }

    private static OperatorNoticeRequest NoticeFor(string kind, SkillVersionView version, SkillEvaluationView evaluation) =>
        new(kind, version.Id, version.Sha256, evaluation.Reach.ToString(), evaluation.ReachReasons);

    private static string Refused(string code) => SkillWorkOutcomes.RefusedPrefix + code;
}

/// <summary>Reason codes the host puts on an operator notice it writes itself.</summary>
internal static class SkillWorkReasons
{
    public const string WorseCase = "worse_case";
}
