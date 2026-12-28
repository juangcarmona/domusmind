using DomusMind.Modules.Knowledge.Contracts;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Knowledge.Search;

/// <summary>
/// The only creator of a <see cref="PermittedScope"/>. It asks every registered owning module, through its contract, which
/// versions the caller may read. A module can grant only its own versions, and a module that fails grants nothing: access
/// narrows, never widens, when something goes wrong.
/// </summary>
internal sealed class ScopeResolver(IEnumerable<IPermittedVersionSource> sources, ILogger<ScopeResolver> logger)
{
    internal static PermittedScope ResolveDocuments(IReadOnlyCollection<PermittedVersion> approved) =>
        new([.. approved.Where(version => version.OwningModule == "documents").Distinct()]);

    public async Task<PermittedScope> ResolveAsync(KnowledgeCaller caller, CancellationToken cancellationToken)
    {
        var granted = new HashSet<PermittedVersion>();
        foreach (var source in sources)
        {
            try
            {
                var versions = await source.PermittedVersionsAsync(caller, cancellationToken);
                foreach (var version in versions.Where(v => string.Equals(v.OwningModule, source.OwningModule, StringComparison.Ordinal)))
                    granted.Add(version);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Permitted versions of module {Module} could not be read; it contributes nothing to this scope.", source.OwningModule);
            }
        }

        return new PermittedScope([.. granted]);
    }
}
