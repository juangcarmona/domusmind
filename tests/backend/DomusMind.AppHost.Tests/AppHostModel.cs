using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace DomusMind.AppHost.Tests;

/// <summary>Builds the AppHost resource model without starting any container or process.</summary>
internal sealed class AppHostModel : IAsyncDisposable
{
    private readonly DistributedApplication app;

    private AppHostModel(DistributedApplication app, IReadOnlyList<IResource> resources)
    {
        this.app = app;
        Resources = resources;
    }

    public IReadOnlyList<IResource> Resources { get; }

    public static async Task<AppHostModel> BuildAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.DomusMind_AppHost>();
        var app = await builder.BuildAsync();
        return new AppHostModel(app, builder.Resources.ToList());
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();

    /// <summary>
    /// Runs the environment callbacks and returns the declared values. Values that need a running endpoint are not
    /// resolved (that would wait for a start); an expression is returned as its format string, so literal parts such as
    /// the database role stay visible and parameter or endpoint parts do not.
    /// </summary>
    public async Task<Dictionary<string, string>> EnvironmentAsync(IResourceWithEnvironment resource)
    {
        var raw = new Dictionary<string, object>();
        var context = new DistributedApplicationExecutionContext(
            new DistributedApplicationExecutionContextOptions(DistributedApplicationOperation.Run) { ServiceProvider = app.Services });
        foreach (var callback in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
            await callback.Callback(new EnvironmentCallbackContext(context, resource, raw));
        return raw.ToDictionary(pair => pair.Key, pair => Describe(pair.Value));
    }

    private static string Describe(object value) => value switch
    {
        string text => text,
        ReferenceExpression expression => expression.Format,
        ParameterResource parameter => $"parameter:{parameter.Name}",
        _ => value.GetType().Name,
    };
}
