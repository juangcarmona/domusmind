namespace DomusMind.Modules.Platform.Queue;

/// <summary>What a request can spend more than once. Children are spent only by delegation.</summary>
internal enum BudgetKind
{
    ModelCalls,
    Tokens,
}

internal sealed record BudgetState(int ModelCallsLimit, int ModelCallsUsed, int TokensLimit, int TokensUsed, int ChildrenLimit, int ChildrenUsed);

internal sealed record DelegationRequest(Guid RootId, Guid ParentId, string Agent, string PayloadJson, string Key, string? Part);

internal enum DelegationOutcome
{
    Created,
    Existing,
    BudgetExhausted,
    RootNotLive,
}

internal sealed record DelegationResult(DelegationOutcome Outcome, Guid? ChildId = null);

/// <summary>One delegated part of a request. The status is read from the child item, so it cannot disagree with it.</summary>
internal sealed record Contribution(Guid ChildId, string Key, string Agent, string Part, string ItemStatus, bool Cancelled, string? Outcome);
