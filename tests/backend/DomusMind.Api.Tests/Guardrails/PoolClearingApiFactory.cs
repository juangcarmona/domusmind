using DomusMind.Api.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using DomusMind.Api.Tests.Languages;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Stops the host before retiring only the pools belonging to its isolated databases.</summary>
internal sealed class PoolClearingApiFactory(string[] connectionStrings, Action<IWebHostBuilder> configure)
    : WebApplicationFactory<ProductionOriginBoundary>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) => configure(builder);

    public override async ValueTask DisposeAsync()
    {
        try { await base.DisposeAsync(); }
        finally
        {
            foreach (var connectionString in connectionStrings) PostgreSqlServer.ClearPool(connectionString);
        }
    }
}
