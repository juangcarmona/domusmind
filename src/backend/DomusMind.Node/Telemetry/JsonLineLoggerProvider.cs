using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Telemetry;

/// <summary>One JSON object per line, ready for Loki. Never writes exception messages.</summary>
public sealed class JsonLineLoggerProvider(TextWriter output, TimeProvider clock, string nodeName, string release) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
