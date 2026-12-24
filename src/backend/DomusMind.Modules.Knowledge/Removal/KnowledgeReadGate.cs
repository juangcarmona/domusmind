namespace DomusMind.Modules.Knowledge.Removal;

internal sealed class KnowledgeReadGate(RemovalReconciler reconciler) : IKnowledgeReadGate
{
    public Task<bool> IsOpenAsync(CancellationToken cancellationToken) => reconciler.ReconcileAsync(full: false, cancellationToken);
}
