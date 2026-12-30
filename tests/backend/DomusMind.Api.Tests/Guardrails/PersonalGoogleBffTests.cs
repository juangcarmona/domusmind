using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DomusMind.Api.Tests.Guardrails;

[Collection(ComposedAppCollection.Name)]
public sealed class PersonalGoogleBffTests(ComposedApp app)
{
    [Fact]
    public async Task Production_requires_a_browser_token_for_Google_consent_and_disconnect()
    {
        const string origin = "https://app.example.test";
        const string calendar = "/api/families/09a8ebe5-9ec7-4894-8e23-d0e075692ef8/members/350eef2a-2665-40b5-9541-c07fe9e69abc/external-calendar-connections";
        const string gmail = "/api/personal/gmail/connections";
        await using var production = await app.StartProductionAsync();
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(origin),
            AllowAutoRedirect = false,
        });

        await AssertRejectedAsync(HttpMethod.Post, calendar + "/google");
        await AssertRejectedAsync(HttpMethod.Post, gmail);
        await AssertRejectedAsync(HttpMethod.Delete, gmail + "/350eef2a-2665-40b5-9541-c07fe9e69abc");

        async Task AssertRejectedAsync(HttpMethod method, string path)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("Origin", origin);
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("csrf_rejected", (await response.Content.ReadFromJsonAsync<CsrfProblem>())?.Code);
        }
    }

    private sealed record CsrfProblem(string Code);
}
