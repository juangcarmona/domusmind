using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using DomusMind.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Tests.Messaging;

public sealed record ProbeCommand(string Text) : ICommand<string>;

public sealed record ProbeQuery(string Text) : IQuery<string>;

/// <summary>Records the order in which the chain parts run.</summary>
public sealed class Trace
{
    public List<string> Steps { get; } = [];
}

public sealed class DeniedException() : Exception("denied");

public sealed class ProbeCommandHandler(Trace trace) : ICommandHandler<ProbeCommand, string>
{
    public Task<string> Handle(ProbeCommand command, CancellationToken cancellationToken)
    {
        trace.Steps.Add("handler");
        if (command.Text == "boom")
        {
            throw new InvalidOperationException("secret household text");
        }

        if (command.Text == "deny")
        {
            throw new DeniedException();
        }

        return Task.FromResult("ok");
    }
}

public sealed class ProbeQueryHandler(Trace trace) : IQueryHandler<ProbeQuery, string>
{
    public Task<string> Handle(ProbeQuery query, CancellationToken cancellationToken)
    {
        trace.Steps.Add("handler");
        if (query.Text == "boom")
        {
            throw new InvalidOperationException("secret household text");
        }

        return Task.FromResult("ok");
    }
}

public sealed class RejectingValidator<T>(Trace trace, params string[] errors) : IValidator<T>
{
    public Task<ValidationResult> Validate(T instance, CancellationToken cancellationToken)
    {
        trace.Steps.Add("validation");
        return Task.FromResult(ValidationResult.Failure(errors));
    }
}

public sealed class AcceptingValidator<T>(Trace trace) : IValidator<T>
{
    public Task<ValidationResult> Validate(T instance, CancellationToken cancellationToken)
    {
        trace.Steps.Add("validation");
        return Task.FromResult(ValidationResult.Success());
    }
}

public sealed class DispatchChainHarness
{
    public Trace Trace { get; } = new();

    public CapturingLoggerProvider Logs { get; } = new();

    public ServiceCollection Services { get; } = new();

    public DispatchChainHarness(bool registerHandlers = true)
    {
        Logs.OnEntry = _ => Trace.Steps.Add("logging");
        Services.AddSingleton(Trace);
        Services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(Logs));
        if (registerHandlers)
        {
            Services.AddTransient<ICommandHandler<ProbeCommand, string>, ProbeCommandHandler>();
            Services.AddTransient<IQueryHandler<ProbeQuery, string>, ProbeQueryHandler>();
        }
    }

    public ICommandDispatcher Commands(IServiceProvider provider)
        => new CommandDispatcher(provider);

    public IQueryDispatcher Queries(IServiceProvider provider)
        => new QueryDispatcher(provider);

    public IServiceProvider Build() => Services.BuildServiceProvider();
}
