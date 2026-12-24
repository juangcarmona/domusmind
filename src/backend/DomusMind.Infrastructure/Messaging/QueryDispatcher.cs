using System.Collections.Concurrent;
using DomusMind.Application.Abstractions.Messaging;

namespace DomusMind.Infrastructure.Messaging;

public sealed class QueryDispatcher : IQueryDispatcher
{
    private static readonly ConcurrentDictionary<(Type Query, Type Response), object> Chains = new();

    private readonly IServiceProvider _serviceProvider;

    public QueryDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<TResponse> Dispatch<TResponse>(
        IQuery<TResponse> query,
        CancellationToken cancellationToken = default)
    {
        var chain = (QueryChain<TResponse>)Chains.GetOrAdd(
            (query.GetType(), typeof(TResponse)),
            key => Activator.CreateInstance(typeof(QueryChain<,>).MakeGenericType(key.Query, key.Response))!);
        return chain.Run(query, _serviceProvider, cancellationToken);
    }
}
