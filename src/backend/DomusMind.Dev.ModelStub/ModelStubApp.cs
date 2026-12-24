namespace DomusMind.Dev.ModelStub;

/// <summary>Development model endpoint that answers like an OpenAI-compatible server without any model (ADR-0028).</summary>
public static class ModelStubApp
{
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);
        return builder.Build();
    }
}
