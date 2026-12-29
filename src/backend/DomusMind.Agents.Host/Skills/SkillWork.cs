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

    public Task<string> HandleAsync(string kind, SkillWorkInput input, string workToken, Guid itemId, CancellationToken cancellationToken,
        IVerifierModel? evaluationModel = null, Action<SkillReviewEvidence>? recordReview = null,
        Func<CancellationToken, Task<bool>>? canAutoActivate = null) =>
        (kind, input.Action) switch
        {
            (SkillWorkKinds.Proposal, SkillActions.Propose) => ProposeAsync(input, workToken, itemId, evaluationModel, recordReview, canAutoActivate, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Approve or SkillActions.Reject) => DecideAsync(input, itemId, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Rollback) => RollbackAsync(input, itemId, cancellationToken),
            (SkillWorkKinds.Decision, SkillActions.Check) => CheckAsync(input, workToken, itemId, evaluationModel, cancellationToken),
            _ => Task.FromResult(Refused("action_not_allowed")),
        };

    private async Task<string> ProposeAsync(SkillWorkInput input, string workToken, Guid itemId,
        IVerifierModel? evaluationModel, Action<SkillReviewEvidence>? recordReview,
        Func<CancellationToken, Task<bool>>? canAutoActivate, CancellationToken cancellationToken)
    {
        if (await store.GetUnverifiedAttemptAsync(itemId, SkillStates.Proposed, cancellationToken) is { } unverified)
            return await NotifyUnverifiedAsync(unverified, OperatorNoticeKinds.SkillUnverified, workToken, itemId, cancellationToken);

        var content = input.Content ?? string.Empty;
        // A replay of the same work (the notice could not be written the first time) resumes the version it stored instead of storing another.
        var proposer = new Actor(input.ActorKind, input.ActorId);
        var version = await store.FindOpenAsync(input.Skill, SkillStore.DigestOf(content), proposer, cancellationToken);
        if (version is null)
        {
            var stored = await store.ProposeAsync(
                input.Skill, input.Format ?? string.Empty, content, input.Summary ?? string.Empty, proposer, cancellationToken);
            if (!stored.Stored) return Refused(stored.Refusal!);
            version = stored.Version!;
        }

        if (version.State is SkillStates.Waiting or SkillStates.Active)
            return await ResumeAsync(version, workToken, itemId, recordReview, cancellationToken);

        SkillEvaluationView? evaluation;
        try
        {
            evaluation = (await verifier.EvaluateAsync(version.Id, version.Sha256, VerifierActor, cancellationToken, evaluationModel)).Evaluation;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            evaluation = null;
        }
        if (evaluation is null)
        {
            await store.RecordUnverifiedAttemptAsync(version, itemId, VerifierActor, cancellationToken);
            return await NotifyUnverifiedAsync(version, OperatorNoticeKinds.SkillUnverified, workToken, itemId, cancellationToken);
        }

        try
        {
            var decision = ActivationPolicy.Decide(evaluation, input.AutoActivation);
            if (decision == ActivationDecision.Activate && canAutoActivate is not null && !await canAutoActivate(cancellationToken))
                decision = ActivationDecision.Wait;

            switch (decision)
            {
                case ActivationDecision.Reject:
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Rejected, VerifierActor, cancellationToken: cancellationToken);
                    return SkillWorkOutcomes.Rejected;
                case ActivationDecision.Activate:
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Active, VerifierActor, evaluation.ActiveVersionId, cancellationToken);
                    await notices.WriteAsync(workToken, itemId, NoticeFor(OperatorNoticeKinds.SkillAutoActivated, version, evaluation), cancellationToken);
                    recordReview?.Invoke(ReviewOf(evaluation));
                    return SkillWorkOutcomes.Activated;
                default:
                    await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Waiting, VerifierActor, cancellationToken: cancellationToken);
                    await notices.WriteAsync(workToken, itemId, NoticeFor(OperatorNoticeKinds.SkillWaiting, version, evaluation), cancellationToken);
                    recordReview?.Invoke(ReviewOf(evaluation));
                    return SkillWorkOutcomes.Waiting;
            }
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }
    }

    private async Task<string> NotifyUnverifiedAsync(SkillVersionView version, string noticeKind, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        await notices.WriteAsync(workToken, itemId,
            new OperatorNoticeRequest(noticeKind, version.Id, version.Sha256,
                ReachLevel.Wide.ToString(), [OperatorNoticeKinds.VerificationUnavailable]), cancellationToken);
        return SkillWorkOutcomes.Unverified;
    }

    /// <summary>The version was already settled by an earlier try of this work; only its notice may be missing, and a notice is written once.</summary>
    private async Task<string> ResumeAsync(SkillVersionView version, string workToken, Guid itemId,
        Action<SkillReviewEvidence>? recordReview, CancellationToken cancellationToken)
    {
        if (await EvaluationOfAsync(version, cancellationToken) is not { } evaluation) return SkillWorkOutcomes.Unverified;
        var active = version.State == SkillStates.Active;
        await notices.WriteAsync(workToken, itemId,
            NoticeFor(active ? OperatorNoticeKinds.SkillAutoActivated : OperatorNoticeKinds.SkillWaiting, version, evaluation), cancellationToken);
        recordReview?.Invoke(ReviewOf(evaluation));
        return active ? SkillWorkOutcomes.Activated : SkillWorkOutcomes.Waiting;
    }

    private async Task<string> DecideAsync(SkillWorkInput input, Guid itemId, CancellationToken cancellationToken)
    {
        if (input.ActorKind is not (SkillActorKinds.Operator or SkillActorKinds.Manager)) return Refused("actor_not_allowed");
        if (input.VersionId is not { } versionId || string.IsNullOrEmpty(input.Digest)) return Refused("invalid_input");

        var version = await store.GetVersionAsync(versionId, cancellationToken);
        if (version is null || !string.Equals(version.Skill, input.Skill, StringComparison.Ordinal)) return Refused(SkillTransitionCodes.UnknownVersion);
        if (!string.Equals(version.Sha256, input.Digest, StringComparison.Ordinal)) return Refused(SkillTransitionCodes.DigestMismatch);
        if (input.Action == SkillActions.Approve && version.State == SkillStates.Active &&
            await store.WasTransitionAppliedByWorkAsync(version.Id, itemId, SkillStates.Waiting, SkillStates.Active, cancellationToken))
            return SkillWorkOutcomes.Applied;

        // LC-AGENT-SKILL: APPROVE moves a version from WAITING only; a reject may also end a proposal that never reached a person.
        var allowed = input.Action == SkillActions.Approve ? version.State == SkillStates.Waiting : version.State is SkillStates.Proposed or SkillStates.Waiting;
        if (!allowed) return Refused(SkillTransitionCodes.IllegalMove);

        var actor = new Actor(input.ActorKind, input.ActorId);
        try
        {
            if (input.Action == SkillActions.Reject)
            {
                await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Rejected, actor, cancellationToken: cancellationToken);
                return SkillWorkOutcomes.Applied;
            }

            var evaluation = await EvaluationOfAsync(version, cancellationToken);
            if (evaluation is null) return Refused("not_evaluated");
            if (ActivationPolicy.Decide(evaluation, autoActivationOn: false) == ActivationDecision.Reject) return Refused("not_passing");
            await store.TransitionAsync(version.Id, version.Sha256, SkillStates.Active, actor, evaluation.ActiveVersionId, cancellationToken,
                resultId: itemId);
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
    internal Task<SkillRollbackPoint?> PreviewRollbackAsync(SkillWorkInput input, CancellationToken cancellationToken) =>
        input.ActorKind == SkillActorKinds.Operator ? store.GetRollbackPointAsync(input.Skill, cancellationToken) : Task.FromResult<SkillRollbackPoint?>(null);

    private async Task<string> RollbackAsync(SkillWorkInput input, Guid itemId, CancellationToken cancellationToken)
    {
        if (input.ActorKind != SkillActorKinds.Operator) return Refused("actor_not_allowed");
        var read = await ReadVersionAsync(input, cancellationToken);
        if (read.Refusal is not null) return read.Refusal;
        var target = read.Version!;
        if (target.State == SkillStates.Active)
            return await store.WasTransitionAppliedByWorkAsync(target.Id, itemId, SkillStates.Retired, SkillStates.Active, cancellationToken)
                ? SkillWorkOutcomes.Applied : Refused("not_earlier");
        if (target.State != SkillStates.Retired) return Refused(SkillTransitionCodes.IllegalMove);

        try
        {
            var active = await store.GetActiveAsync(target.Skill, cancellationToken);
            if (input.ExpectedActiveVersionId is { } expected && active.Id != expected) return Refused(SkillTransitionCodes.Stale);
            if (active.Number <= target.Number) return Refused("not_earlier");
            await store.TransitionAsync(target.Id, target.Sha256, SkillStates.Active, new Actor(input.ActorKind, input.ActorId),
                active.Id, cancellationToken, resultId: itemId);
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
    private async Task<string> CheckAsync(SkillWorkInput input, string workToken, Guid itemId,
        IVerifierModel? evaluationModel, CancellationToken cancellationToken)
    {
        if (input.ActorKind != SkillActorKinds.Product) return Refused("actor_not_allowed");
        if (await store.GetUnverifiedAttemptAsync(itemId, SkillStates.Active, cancellationToken) is { } unverified)
            return await NotifyUnverifiedAsync(unverified, OperatorNoticeKinds.SkillPostCheckUnverified, workToken, itemId, cancellationToken);
        var read = await ReadVersionAsync(input, cancellationToken);
        if (read.Refusal is not null) return read.Refusal;
        var current = read.Version!;
        if (await store.WasTransitionAppliedByWorkAsync(current.Id, itemId, SkillStates.Active, SkillStates.Retired, cancellationToken))
            return await NotifyRollbackAsync(current, workToken, itemId, cancellationToken);
        if (current.State != SkillStates.Active) return Refused("not_active");

        var evaluation = await EvaluationOfAsync(current, cancellationToken);
        var previous = evaluation is null
            ? await store.GetPreviousRetiredAsync(current.Skill, current.Number, cancellationToken)
            : await store.GetVersionAsync(evaluation.ActiveVersionId, cancellationToken);
        if (previous is null || previous.Skill != current.Skill || previous.State != SkillStates.Retired)
            return Refused("no_earlier_version");

        IReadOnlyList<CaseResult> results;
        try
        {
            results = await verifier.CompareAsync(previous, current, cancellationToken, evaluationModel);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            await store.RecordUnverifiedAttemptAsync(current, itemId, VerifierActor, cancellationToken);
            return await NotifyUnverifiedAsync(current, OperatorNoticeKinds.SkillPostCheckUnverified, workToken, itemId, cancellationToken);
        }

        if (results.Count == 0) return Refused(EvaluationRefusals.NoCases);
        if (!results.Any(r => r.ActivePassed && !r.ProposedPassed)) return SkillWorkOutcomes.Checked;

        try
        {
            await store.TransitionAsync(previous.Id, previous.Sha256, SkillStates.Active, new Actor(input.ActorKind, input.ActorId),
                requireActiveVersionId: current.Id, cancellationToken: cancellationToken, resultId: itemId);
        }
        catch (SkillTransitionException ex)
        {
            return Refused(ex.Code);
        }

        return await NotifyRollbackAsync(current, workToken, itemId, cancellationToken);
    }

    private async Task<string> NotifyRollbackAsync(
        SkillVersionView current, string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        // The reach of the rolled-back version as it was evaluated; Wide when no evaluation is stored.
        var reach = (await EvaluationOfAsync(current, cancellationToken))?.Reach ?? ReachLevel.Wide;
        await notices.WriteAsync(workToken, itemId,
            new OperatorNoticeRequest(OperatorNoticeKinds.SkillRolledBack, current.Id, current.Sha256, reach.ToString(), [SkillWorkReasons.WorseCase]), cancellationToken);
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

    private static SkillReviewEvidence ReviewOf(SkillEvaluationView evaluation) =>
        new(evaluation.VersionId, evaluation.Sha256, evaluation.VerifierVersion, evaluation.ActiveSha256,
            evaluation.Reach.ToString(), evaluation.ReachReasons, evaluation.AllPass, evaluation.NoWorse,
            [.. evaluation.Cases.Select(c => new SkillReviewCase(c.CaseId, c.ActivePassed, c.ProposedPassed, c.ActiveFailures, c.ProposedFailures))]);

    private static OperatorNoticeRequest NoticeFor(string kind, SkillVersionView version, SkillEvaluationView evaluation) =>
        new(kind, version.Id, version.Sha256, evaluation.Reach.ToString(), evaluation.ReachReasons);

    private static string Refused(string code) => SkillWorkOutcomes.RefusedPrefix + code;
}

/// <summary>Reason codes the host puts on an operator notice it writes itself.</summary>
internal static class SkillWorkReasons
{
    public const string WorseCase = "worse_case";
}
