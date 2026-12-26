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
/// ledger obligation is enforced by listing the reconciling modules.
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

    /// <summary>Modules that hold removable content and so reconcile against the removal ledger (ADR-0027 decision 4). A new module with removable content is added here with its reconciliation.</summary>
    private static readonly string[] ReconcilingModules = ["DomusMind.Modules.Knowledge", "DomusMind.Modules.Documents"];

    /// <summary>The read gate each reconciling module keeps closed until the latest record is applied.</summary>
    private static readonly Dictionary<string, string> ReadGates = new()
    {
        ["DomusMind.Modules.Knowledge"] = "interface IKnowledgeReadGate",
        ["DomusMind.Modules.Documents"] = "interface IDocumentReadGate",
    };

    [Fact]
    public void Every_module_with_removable_content_reconciles_against_the_removal_ledger()
    {
        ReconcilingModules.Should().NotBeEmpty("a scan over no module would pass vacuously");
        foreach (var module in ReconcilingModules)
        {
            var directory = Path.Combine(RepositoryPaths.Backend, module);
            Directory.Exists(directory).Should().BeTrue($"{module} must exist");
            var files = RepositoryPaths.SourceFiles(directory).Select(f => (Path: f, Text: File.ReadAllText(f))).ToArray();
            files.Length.Should().BeGreaterThan(5);

            var references = System.Xml.Linq.XDocument.Load(Path.Combine(directory, module + ".csproj")).Descendants()
                .Where(e => e.Name.LocalName == "ProjectReference")
                .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')));
            references.Should().Contain("DomusMind.Modules.Removals.Contracts", $"{module} reads the ledger through its contract");

            files.Should().Contain(f => f.Text.Contains(": IHostedService", StringComparison.Ordinal) && f.Text.Contains("Reconcil", StringComparison.Ordinal),
                $"{module} reconciles when the core starts");
            files.Should().Contain(f => f.Text.Contains("ReadAllAsync", StringComparison.Ordinal) && f.Text.Contains("ReadSinceAsync", StringComparison.Ordinal),
                $"{module} applies the whole ledger after a restore or a rebuild and the new records while running");
            files.Should().Contain(f => f.Text.Contains(ReadGates[module], StringComparison.Ordinal),
                $"{module} keeps its reads closed until the latest record is applied");
        }
    }

    [Fact]
    public void No_module_outside_the_list_reads_the_ledger()
    {
        var readers = Directory.EnumerateDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(d => !d.EndsWith(".Contracts", StringComparison.Ordinal) && !d.EndsWith("Removals", StringComparison.Ordinal))
            .Where(d => RepositoryPaths.SourceFiles(d).Any(f => File.ReadAllText(f).Contains("IRemovalLedger", StringComparison.Ordinal)))
            .Select(d => Path.GetFileName(d))
            .ToArray();

        readers.Should().BeSubsetOf(ReconcilingModules, "every module that reads the ledger is declared as a reconciling module");
    }
}
