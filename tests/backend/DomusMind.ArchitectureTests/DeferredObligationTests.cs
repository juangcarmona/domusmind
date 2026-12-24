using System.Diagnostics;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.ArchitectureTests;

/// <summary>
/// Obligations of ADR-0024. The marker obligation is enforced at the ADR-0025 request chain (log half; the trace half
/// has no activities until request tracing exists) and over HTTP in Api.Tests; the removal
/// ledger obligation stays recorded as a skipped test until its subject exists.
/// </summary>
public sealed class DeferredObligationTests
{
    private const string Marker = "MARKER-7f3a-household-secret";

    public sealed record MarkerCommand(string Text) : ICommand<string>;

    public sealed record MarkerQuery(string Text) : IQuery<string>;

    public sealed class MarkerCommandHandler : ICommandHandler<MarkerCommand, string>
    {
        public Task<string> Handle(MarkerCommand command, CancellationToken cancellationToken)
            => command.Text.StartsWith("throw", StringComparison.Ordinal)
                ? throw new InvalidOperationException($"failed on {command.Text}")
                : Task.FromResult(command.Text);
    }

    public sealed class MarkerQueryHandler : IQueryHandler<MarkerQuery, string>
    {
        public Task<string> Handle(MarkerQuery query, CancellationToken cancellationToken)
            => query.Text.StartsWith("throw", StringComparison.Ordinal)
                ? throw new InvalidOperationException($"failed on {query.Text}")
                : Task.FromResult(query.Text);
    }

    public sealed class RejectingCommandValidator : IValidator<MarkerCommand>
    {
        public Task<ValidationResult> Validate(MarkerCommand instance, CancellationToken cancellationToken)
            => Task.FromResult(instance.Text.StartsWith("invalid", StringComparison.Ordinal)
                ? ValidationResult.Failure("text_invalid")
                : ValidationResult.Success());
    }

    public sealed class RejectingQueryValidator : IValidator<MarkerQuery>
    {
        public Task<ValidationResult> Validate(MarkerQuery instance, CancellationToken cancellationToken)
            => Task.FromResult(instance.Text.StartsWith("invalid", StringComparison.Ordinal)
                ? ValidationResult.Failure("text_invalid")
                : ValidationResult.Success());
    }

    private static async Task Swallow(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception)
        {
            // The outcome under test is what was logged, not what was thrown.
        }
    }

    [Fact]
    public async Task Marker_text_sent_through_a_request_appears_in_no_log_or_trace()
    {
        var logs = new CapturingLoggerProvider();
        using var traces = new CapturingActivityListener();
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        services.AddTransient<ICommandHandler<MarkerCommand, string>, MarkerCommandHandler>();
        services.AddTransient<IQueryHandler<MarkerQuery, string>, MarkerQueryHandler>();
        services.AddTransient<IValidator<MarkerCommand>, RejectingCommandValidator>();
        services.AddTransient<IValidator<MarkerQuery>, RejectingQueryValidator>();
        var provider = services.BuildServiceProvider();
        var commands = new CommandDispatcher(provider);
        var queries = new QueryDispatcher(provider);

        foreach (var prefix in new[] { "ok", "invalid", "throw" })
        {
            var text = $"{prefix}-{Marker}";
            await Swallow(() => commands.Dispatch(new MarkerCommand(text)));
            await Swallow(() => queries.Dispatch(new MarkerQuery(text)));
        }

        logs.Entries.Should().NotBeEmpty("the chain must log completion so the assertion is not vacuous");
        logs.AllText().Should().NotContain(Marker);
        traces.AllText().Should().NotContain(Marker);
    }

    [Fact(Skip = "Gap: needs the removal ledger content of ADR-0027; no module has removable content yet.")]
    public void Every_module_with_removable_content_reconciles_against_the_removal_ledger()
    {
    }
}
