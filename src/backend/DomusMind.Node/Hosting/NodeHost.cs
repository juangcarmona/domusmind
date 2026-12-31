using DomusMind.Node.Actions;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Polling;
using DomusMind.Node.Readers;
using DomusMind.Node.Recipes;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Hosting;

/// <summary>The program entry: <c>enrol &lt;config&gt; &lt;token&gt;</c>, <c>run &lt;config&gt;</c>, <c>check-policy &lt;path&gt;</c> and <c>recipe-digest &lt;folder&gt;</c>. Exit codes: 0 done, 1 failed, 2 usage.</summary>
public static class NodeHost
{
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(30);

    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken, TimeSpan? pollInterval = null)
    {
        switch (args)
        {
            case ["check-policy", var path]:
                var state = PolicyLoader.Load(path);
                output.WriteLine($"policy version={state.Info.Version} hash={state.Info.Hash} usable={state.Policy is not null}");
                return state.Policy is null ? 1 : 0;
            case ["recipe-digest", var folder]:
                var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
                var recipe = InstalledRecipe.Load(Path.GetDirectoryName(full) ?? string.Empty, Path.GetFileName(full));
                output.WriteLine(recipe?.Digest ?? "the folder is not a valid recipe");
                return recipe is null ? 1 : 0;
            case ["enrol", var configPath, var token]:
                return await WithIdentityAsync(configPath, error, (config, identity) => EnrolAsync(config, identity, token, output, error, cancellationToken));
            case ["run", var configPath]:
                return await WithIdentityAsync(configPath, error, (config, identity) => PollAsync(config, identity, output, pollInterval ?? DefaultInterval, cancellationToken));
            default:
                error.WriteLine("usage: domusmind-node enrol <config> <token> | run <config> | check-policy <path> | recipe-digest <folder>");
                return 2;
        }
    }

    private static async Task<int> WithIdentityAsync(string configPath, TextWriter error, Func<NodeConfig, NodeIdentity, Task<int>> action)
    {
        var config = NodeConfigLoader.Load(configPath);
        if (config is null)
        {
            error.WriteLine("the configuration file is missing or invalid");
            return 1;
        }

        NodeIdentity identity;
        try
        {
            identity = NodeIdentity.Load(config);
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine("the certificate, key or trust anchor cannot be read");
            return 1;
        }

        using (identity)
        {
            return await action(config, identity);
        }
    }

    private static async Task<int> EnrolAsync(NodeConfig config, NodeIdentity identity, string token, TextWriter output, TextWriter error, CancellationToken cancellationToken)
    {
        using var http = Client(config, identity);
        try
        {
            await new CoreClient(http).EnrolAsync(token, config.NodeName, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
        {
            error.WriteLine($"enrolment failed: {ex.GetType().Name}");
            return 1;
        }

        using var provider = new JsonLineLoggerProvider(output, TimeProvider.System, config.NodeName, typeof(NodeHost).Assembly.GetName().Version?.ToString() ?? "0");
        NodeLog.NodeEnrolled(provider.CreateLogger("DomusMind.Node"), config.NodeName);
        return 0;
    }

    private static async Task<int> PollAsync(NodeConfig config, NodeIdentity identity, TextWriter output, TimeSpan interval, CancellationToken cancellationToken)
    {
        var clock = TimeProvider.System;
        var release = typeof(NodeHost).Assembly.GetName().Version?.ToString() ?? "0";
        using var provider = new JsonLineLoggerProvider(output, clock, config.NodeName, release);
        var logger = provider.CreateLogger("DomusMind.Node");
        var metrics = new NodeMetrics();
        var reporter = new ResultReporter(config.NodeName, clock, metrics, logger);
        var units = new SystemctlUnitControl();
        var readings = new ReadingRunner(new ProcHostProbe(), units, reporter);
        var keys = new FileIdempotencyStore(config.StateDirectory);
        var executor = new RequestExecutor(
            readings,
            new ActionRunner(units, keys, reporter),
            new RecipeRunner(units, keys, reporter, clock));
        using var http = Client(config, identity);
        var poller = new RequestPoller(
            new CoreClient(http),
            () => PolicyLoader.Load(config.PolicyPath),
            executor,
            metrics,
            new Backoff(TimeSpan.FromSeconds(2), TimeSpan.FromMinutes(5), Random.Shared.NextDouble),
            interval,
            (wait, token) => Task.Delay(wait, clock, token),
            () => identity.ExpiryDays(clock),
            () => Publish(metrics, config.MetricsDirectory),
            logger);
        if (config.Execution is not null && OperatingSystem.IsLinux())
        {
            using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var ordinary = poller.RunAsync(stopping.Token);
            var isolated = new ExecutionPoller(config, new ExecutionCoreClient(http), readings, clock, logger).RunAsync(stopping.Token);
            var preparation = config.Execution.RepositoryPolicyPath is not null
                ? new RepositoryPoller(config, new ExecutionCoreClient(http), clock, logger).RunAsync(stopping.Token)
                : Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
            var application = config.Execution.ApplicationPolicyPath is not null
                ? new ApplicationPoller(config, new ExecutionCoreClient(http), clock, logger).RunAsync(stopping.Token)
                : Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token);
            await Task.WhenAny(ordinary, isolated, preparation, application);
            stopping.Cancel();
            await Task.WhenAll(ordinary, isolated, preparation, application);
        }
        else await poller.RunAsync(cancellationToken);
        return 0;
    }

    private static HttpClient Client(NodeConfig config, NodeIdentity identity) =>
        new(identity.CreateHandler(), disposeHandler: true) { BaseAddress = new Uri(config.CoreUrl), Timeout = TimeSpan.FromSeconds(60) };

    /// <summary>A metrics file that cannot be written must not stop the node; the collector sees the stale file instead.</summary>
    private static void Publish(NodeMetrics metrics, string directory)
    {
        try
        {
            metrics.WriteTextfile(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
