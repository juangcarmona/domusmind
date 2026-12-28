using DomusMind.Agents.Host.Core;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Agents.Host.Tests;

/// <summary>The Production core refuses any request not addressed to its HTTPS origin; the host names that origin on every call.</summary>
public sealed class CoreOriginHeadersTests
{
    private static HttpClient CoreClient(string? origin)
    {
        var app = AgentsHostApp.Create([], builder =>
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Core:BaseUrl"] = "http://domusmind:8080",
                ["Core:Origin"] = origin,
            });
        });
        return app.Services.GetRequiredService<IHttpClientFactory>().CreateClient(Core.CoreClient.HttpClientName);
    }

    [Fact]
    public void A_configured_origin_is_sent_as_forwarded_scheme_and_host()
    {
        var client = CoreClient("https://home.example.test");

        client.BaseAddress.Should().Be(new Uri("http://domusmind:8080/"));
        client.DefaultRequestHeaders.GetValues("X-Forwarded-Proto").Should().ContainSingle().Which.Should().Be("https");
        client.DefaultRequestHeaders.GetValues("X-Forwarded-Host").Should().ContainSingle().Which.Should().Be("home.example.test");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    public void Without_a_usable_origin_no_forwarded_header_is_sent(string? origin)
    {
        var client = CoreClient(origin);

        client.DefaultRequestHeaders.Contains("X-Forwarded-Proto").Should().BeFalse();
        client.DefaultRequestHeaders.Contains("X-Forwarded-Host").Should().BeFalse();
    }
}
