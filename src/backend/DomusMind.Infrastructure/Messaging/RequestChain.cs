using System.Diagnostics;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Infrastructure.Messaging;

/// <summary>
/// Validation step: runs every registered validator, reports all error codes together and never calls the
/// inner handler when any validator fails.
/// </summary>
internal static class RequestValidation
{
    public static async Task Ensure<T>(
        IEnumerable<IValidator<T>> validators, T request, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        foreach (var validator in validators)
        {
            var result = await validator.Validate(request, cancellationToken);
            errors.AddRange(result.Errors);
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }
}

internal sealed class ValidationCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
    {
        await RequestValidation.Ensure(validators, command, cancellationToken);
        return await inner.Handle(command, cancellationToken);
    }
}

internal sealed class ValidationQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
    {
        await RequestValidation.Ensure(validators, query, cancellationToken);
        return await inner.Handle(query, cancellationToken);
    }
}

/// <summary>Logging step: wraps everything inside it and writes one completion entry.</summary>
internal static class RequestLogging
{
    /// <summary>
    /// Name of a request in logs. One-file use cases (ADR-0026) nest their request as <c>Query</c> or <c>Command</c>,
    /// so a nested type is named with its declaring use case, for example <c>GetSupportedLanguages.Query</c>.
    /// </summary>
    public static string NameOf(Type requestType) =>
        requestType.DeclaringType is { } declaring ? $"{NameOf(declaring)}.{requestType.Name}" : requestType.Name;

    public static async Task<TResponse> Run<TResponse>(
        ILogger logger, string requestType, Func<Task<TResponse>> next)
    {
        var started = Stopwatch.GetTimestamp();
        var outcome = RequestLog.Success;
        var failureType = "none";
        try
        {
            return await next();
        }
        catch (RequestValidationException)
        {
            outcome = RequestLog.ValidationFailed;
            failureType = nameof(RequestValidationException);
            throw;
        }
        catch (Exception exception)
        {
            outcome = RequestLog.Failed;
            failureType = exception.GetType().Name;
            throw;
        }
        finally
        {
            RequestLog.Completed(
                logger,
                requestType,
                outcome,
                (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                failureType,
                Activity.Current?.TraceId.ToString() ?? "none");
        }
    }
}

internal sealed class LoggingCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    ILogger logger) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
        => RequestLogging.Run(logger, RequestLogging.NameOf(typeof(TCommand)), () => inner.Handle(command, cancellationToken));
}

internal sealed class LoggingQueryDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    ILogger logger) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
        => RequestLogging.Run(logger, RequestLogging.NameOf(typeof(TQuery)), () => inner.Handle(query, cancellationToken));
}

/// <summary>Stands in for an unregistered handler so that logging still wraps the resolution failure.</summary>
internal sealed class MissingCommandHandler<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
        => throw MissingHandler.For(typeof(ICommandHandler<TCommand, TResponse>), "command");
}

internal sealed class MissingQueryHandler<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
        => throw MissingHandler.For(typeof(IQueryHandler<TQuery, TResponse>), "query");
}

internal static class MissingHandler
{
    public static HandlerResolutionException For(Type handlerType, string kind)
        => new(
            handlerType.FullName ?? handlerType.Name,
            $"No {kind} handler registration found for {handlerType.Name}.");
}

/// <summary>Builds the fixed chain: logging wraps validation wraps the handler. No scanning, no package.</summary>
internal abstract class CommandChain<TResponse>
{
    public abstract Task<TResponse> Run(
        ICommand<TResponse> command, IServiceProvider provider, CancellationToken cancellationToken);
}

internal sealed class CommandChain<TCommand, TResponse> : CommandChain<TResponse>
    where TCommand : ICommand<TResponse>
{
    public override Task<TResponse> Run(
        ICommand<TResponse> command, IServiceProvider provider, CancellationToken cancellationToken)
    {
        var handler = provider.GetService<ICommandHandler<TCommand, TResponse>>()
            ?? new MissingCommandHandler<TCommand, TResponse>();
        var chain = new LoggingCommandDecorator<TCommand, TResponse>(
            new ValidationCommandDecorator<TCommand, TResponse>(
                handler, provider.GetServices<IValidator<TCommand>>()),
            RequestChainLogger.For(provider));
        return chain.Handle((TCommand)command, cancellationToken);
    }
}

internal abstract class QueryChain<TResponse>
{
    public abstract Task<TResponse> Run(
        IQuery<TResponse> query, IServiceProvider provider, CancellationToken cancellationToken);
}

internal sealed class QueryChain<TQuery, TResponse> : QueryChain<TResponse>
    where TQuery : IQuery<TResponse>
{
    public override Task<TResponse> Run(
        IQuery<TResponse> query, IServiceProvider provider, CancellationToken cancellationToken)
    {
        var handler = provider.GetService<IQueryHandler<TQuery, TResponse>>()
            ?? new MissingQueryHandler<TQuery, TResponse>();
        var chain = new LoggingQueryDecorator<TQuery, TResponse>(
            new ValidationQueryDecorator<TQuery, TResponse>(
                handler, provider.GetServices<IValidator<TQuery>>()),
            RequestChainLogger.For(provider));
        return chain.Handle((TQuery)query, cancellationToken);
    }
}

internal static class RequestChainLogger
{
    public static ILogger For(IServiceProvider provider)
        => provider.GetService<ILoggerFactory>()?.CreateLogger("DomusMind.Application.RequestChain")
            ?? NullLogger.Instance;
}
