using DomusMind.Modules.Knowledge.Contracts;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Knowledge.Search;

internal sealed class ScopeResolver(IEnumerable<IPermittedVersionSource> sources, ILogger<ScopeResolver> logger)
{
    public Task<PermittedScope> ResolveAsync(KnowledgeCaller caller, CancellationToken cancellationToken)
    {
        GC.KeepAlive((sources, logger, caller));
        throw new NotImplementedException();
    }
}
