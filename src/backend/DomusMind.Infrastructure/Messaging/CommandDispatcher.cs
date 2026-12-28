using System.Collections.Concurrent;
using DomusMind.Application.Abstractions.Messaging;

namespace DomusMind.Infrastructure.Messaging;

public sealed class CommandDispatcher : ICommandDispatcher
{
    private static readonly ConcurrentDictionary<(Type Command, Type Response), object> Chains = new();

    private readonly IServiceProvider _serviceProvider;

    public CommandDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<TResponse> Dispatch<TResponse>(
        ICommand<TResponse> command,
        CancellationToken cancellationToken = default)
    {
        var chain = (CommandChain<TResponse>)Chains.GetOrAdd(
            (command.GetType(), typeof(TResponse)),
            key => Activator.CreateInstance(typeof(CommandChain<,>).MakeGenericType(key.Command, key.Response))!);
        return chain.Run(command, _serviceProvider, cancellationToken);
    }
}
