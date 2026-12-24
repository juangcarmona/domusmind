namespace DomusMind.Modules.Platform.Queue;

internal sealed partial class WorkQueue
{
    public Task<bool> TrySpendAsync(Guid rootId, BudgetKind kind, int amount, CancellationToken ct) => throw new NotImplementedException();

    public Task<BudgetState?> GetBudgetAsync(Guid rootId, CancellationToken ct) => throw new NotImplementedException();

    public Task<DelegationResult> DelegateAsync(DelegationRequest request, CancellationToken ct) => throw new NotImplementedException();

    public Task<bool> CancelTreeAsync(Guid rootId, CancellationToken ct) => throw new NotImplementedException();

    public Task<IReadOnlyList<Contribution>> ContributionsAsync(Guid rootId, CancellationToken ct) => throw new NotImplementedException();
}
