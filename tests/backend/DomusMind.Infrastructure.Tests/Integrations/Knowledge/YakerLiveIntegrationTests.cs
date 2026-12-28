using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Infrastructure.Integrations.Knowledge;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Integrations.Knowledge;

public sealed class YakerLiveFactAttribute : FactAttribute
{
    public YakerLiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("DOMUSMIND_YAKER_LIVE_TEST") != "1")
            Skip = "Requires the isolated Yaker and Keycloak development services.";
    }
}

public sealed class YakerLiveIntegrationTests
{
    [YakerLiveFact]
    public async Task KeycloakServiceCredentials_PublishSearchReplaceAndWithdrawSyntheticDocument()
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var services = new ServiceCollection();
        services.AddYakerIntegration(configuration);
        await using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<YakerOptions>>().Value;
        Assert.True(options.Enabled);
        Assert.True(new Uri(options.BaseUrl).IsLoopback);
        Assert.True(new Uri(options.TokenEndpoint).IsLoopback);
        Assert.Equal("household-documents-dev", options.Domain);

        var client = provider.GetRequiredService<IYakerClient>();
        var tokens = provider.GetRequiredService<YakerTokenProvider>();
        using var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient(YakerClient.HttpClientName);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        var ct = deadline.Token;
        var id = Guid.NewGuid().ToString("N");
        var source = $"domusmind-dev/{id}.md";
        var marker = $"DOC-{id}";
        var replacement = $"NEW-{id}";
        var baseUri = new Uri(options.BaseUrl);

        await AssertDenied(http, baseUri, "v1/domains/household-documents-dev/search", null,
            HttpStatusCode.Unauthorized, ct);
        await AssertDenied(http, baseUri, "v1/domains/household-documents-dev/search",
            await tokens.GetPublisherTokenAsync(ct), HttpStatusCode.Forbidden, ct);
        await AssertDenied(http, baseUri, "v1/domains/another-domain/search",
            await tokens.GetReaderTokenAsync(ct), HttpStatusCode.Forbidden, ct);

        var readerToken = await tokens.GetReaderTokenAsync(ct);
        using (var request = new HttpRequestMessage(HttpMethod.Put,
            new Uri(baseUri, $"v1/domains/household-documents-dev/sources/{Uri.EscapeDataString(source)}")))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", readerToken);
            request.Content = JsonContent.Create(new YakerPublication("r1", "text/markdown", "Synthetic only.", null, null));
            using var response = await http.SendAsync(request, ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        string? activeRevision = null;
        try
        {
            var first = await client.PublishAsync(source, new("r1", "text/markdown",
                $"# Synthetic handbook\n{marker}: the blue storage box contains spare batteries.",
                $"urn:domusmind:development:{id}", null), ct);
            await WaitForReady(client, first.Id, ct);
            activeRevision = "r1";

            var textResults = await client.SearchAsync(marker, YakerSearchMode.Text, 5, ct);
            Assert.Contains(textResults, x => x.SourceKey == source && x.Revision == "r1" && x.Text.Contains(marker));
            var semanticResults = await client.SearchAsync("Where can I find spare batteries?", YakerSearchMode.Semantic, 5, ct);
            Assert.Contains(semanticResults, x => x.SourceKey == source && x.Reference == $"urn:domusmind:development:{id}");

            var second = await client.PublishAsync(source, new("r2", "text/markdown",
                $"# Synthetic handbook\n{replacement}: spare batteries are in the green storage box.",
                $"urn:domusmind:development:{id}", "r1"), ct);
            await WaitForReady(client, second.Id, ct);
            activeRevision = "r2";
            var replaced = await client.SearchAsync(replacement, YakerSearchMode.Text, 5, ct);
            Assert.Contains(replaced, x => x.SourceKey == source && x.Revision == "r2" && x.Text.Contains(replacement));
            Assert.DoesNotContain(await client.SearchAsync(marker, YakerSearchMode.Text, 5, ct),
                x => x.SourceKey == source && x.Revision == "r1");

            await client.WithdrawAsync(source, "r2", ct);
            activeRevision = null;
            Assert.DoesNotContain(await client.SearchAsync(replacement, YakerSearchMode.Text, 5, ct), x => x.SourceKey == source);
            Assert.DoesNotContain(await client.SearchAsync("Where are spare batteries?", YakerSearchMode.Semantic, 5, ct), x => x.SourceKey == source);
        }
        finally
        {
            if (activeRevision is not null)
                await client.WithdrawAsync(source, activeRevision, CancellationToken.None);
        }
    }

    private static async Task AssertDenied(HttpClient http, Uri baseUri, string path, string? token,
        HttpStatusCode expected, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, path))
        {
            Content = JsonContent.Create(new { query = "synthetic", mode = "text", limit = 5 }),
        };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, cancellationToken);
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task WaitForReady(IYakerClient client, Guid operationId, CancellationToken cancellationToken)
    {
        while (true)
        {
            var operation = await client.GetOperationAsync(operationId, cancellationToken);
            if (operation.State == "ready")
                return;
            Assert.Equal("pending", operation.State);
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
        }
    }
}
