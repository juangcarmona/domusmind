using System.Net;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Infrastructure.Integrations.Knowledge;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Knowledge;

public sealed class YakerRestrictedLiveFactAttribute : FactAttribute
{
    public YakerRestrictedLiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_YAKER_RESTRICTED_LIVE_TEST") != "1")
            Skip = "Requires the isolated Yaker Documents pilot with restricted search.";
    }
}

public sealed class YakerRestrictedLiveIntegrationTests
{
    [YakerRestrictedLiveFact]
    public async Task RestrictedPilot_PublishesSearchesExactRevisionAndWithdrawsSyntheticMenu()
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        await using var services = new ServiceCollection().AddYakerIntegration(configuration).BuildServiceProvider();
        var options = services.GetRequiredService<IOptions<YakerOptions>>().Value;
        Assert.True(options.Enabled);
        Assert.True(new Uri(options.BaseUrl).IsLoopback);
        Assert.True(new Uri(options.TokenEndpoint).IsLoopback);
        Assert.Equal("household-documents-pilot", options.Domain);

        var client = services.GetRequiredService<IYakerClient>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var sourceKey = $"document-{Guid.NewGuid():D}";
        const string revision = "pilot-transport-v1";
        var source = new YakerSourceRevision(sourceKey, revision);
        YakerOperation? published = null;
        try
        {
            published = await client.PublishAsync(sourceKey, new(revision, "text/plain",
                "Menú del colegio\nLunes: lentejas, arroz con verduras y pera.\nMartes: sopa y tortilla.", null, null), ct);
            do
            {
                published = await client.GetOperationAsync(published.Id, ct);
                if (published.State != "pending") break;
                await Task.Delay(250, ct);
            } while (true);
            Assert.Equal(revision, published.ActiveRevision);
            Assert.Equal("ready", published.State);

            foreach (var mode in new[] { YakerSearchMode.Text, YakerSearchMode.Semantic })
            {
                var hit = Assert.Single(await client.SearchRestrictedAsync("lentejas", mode, 5, [source], ct));
                Assert.Equal(sourceKey, hit.SourceKey);
                Assert.Equal(revision, hit.Revision);
                Assert.Null(hit.Reference);
                Assert.InRange(hit.StartLine, 1, 2);
                Assert.InRange(hit.EndLine, 2, 3);
            }

            Assert.Empty(await client.SearchRestrictedAsync("lentejas", YakerSearchMode.Text, 5,
                [source with { Revision = "superseded" }], ct));
            Assert.Empty(await client.SearchRestrictedAsync("lentejas", YakerSearchMode.Semantic, 5, [], ct));
            var forbidden = await Assert.ThrowsAsync<YakerRequestException>(() =>
                client.SearchAsync("lentejas", YakerSearchMode.Text, 5, ct));
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            await client.WithdrawAsync(sourceKey, revision, ct);
            Assert.Empty(await client.SearchRestrictedAsync("lentejas", YakerSearchMode.Text, 5, [source], ct));
            published = null;
        }
        finally
        {
            if (published is not null)
                await client.WithdrawAsync(sourceKey, revision, CancellationToken.None);
        }
    }
}
