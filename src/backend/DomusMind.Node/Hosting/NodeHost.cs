namespace DomusMind.Node.Hosting;

/// <summary>The program entry: <c>enrol &lt;config&gt; &lt;token&gt;</c>, <c>run &lt;config&gt;</c> and <c>check-policy &lt;path&gt;</c>.</summary>
public static class NodeHost
{
    public static Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, CancellationToken cancellationToken, TimeSpan? pollInterval = null) =>
        throw new NotImplementedException();
}
