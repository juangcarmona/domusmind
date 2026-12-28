using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Who may call each endpoint: declared in architecture/endpoint-access.txt and checked with real requests (#574).</summary>
[Collection(ComposedAppCollection.Name)]
public sealed partial class AccessGuardrails(ComposedApp app)
{
    internal static readonly string[] Rules = ["anonymous-refusal", "access-refusal", "access-admission", "household-boundary", "household-boundary-unproven"];

    private static readonly string[] AgentPolicies = ["AgentHostWork", "AgentHostClaim"];
    private static readonly string[] OperatorPolicies = ["PlatformOperator", "OperationOperator", "OperateHomeConnections"];

    [Fact]
    public void Every_endpoint_declares_who_may_call_it()
    {
        var mapped = app.Endpoints.Select(EndpointName.Of).Distinct().ToArray();
        mapped.Length.Should().BeGreaterThan(300, "an empty scan would prove nothing");
        var declared = AccessMatrix.Read().Select(entry => entry.Endpoint).ToArray();

        mapped.Except(declared).Should().BeEmpty("each endpoint is declared in architecture/endpoint-access.txt with its audience and the source of the decision");
        declared.Except(mapped).Should().BeEmpty("these endpoints no longer exist; remove them from architecture/endpoint-access.txt");
    }

    [Fact]
    public void The_authorization_of_an_endpoint_fits_its_declared_audience()
    {
        var audiences = AccessMatrix.Read().ToDictionary(entry => entry.Endpoint, entry => entry.Audience);

        app.Endpoints.Where(endpoint => audiences.TryGetValue(EndpointName.Of(endpoint), out var audience) && !Fits(endpoint, audience))
            .Select(EndpointName.Of).Should().BeEmpty("the policy on the route is weaker than, or different from, the audience that is declared");
    }

    internal static bool Fits(RouteEndpoint endpoint, string audience)
    {
        var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
        var authorization = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        var policies = authorization.Select(data => data.Policy).ToArray();
        var open = anonymous || authorization.Count == 0;
        return audience switch
        {
            AccessMatrix.Public => open,
            AccessMatrix.Agent => !open && policies.Any(AgentPolicies.Contains),
            AccessMatrix.Operator => !open && policies.Any(OperatorPolicies.Contains),
            _ => !open && !policies.Any(AgentPolicies.Contains),
        };
    }

    [Fact]
    public async Task Only_public_endpoints_answer_an_anonymous_caller()
    {
        using var client = app.CreateClient();
        var closed = Except(AccessMatrix.Public);
        var answered = new List<string>();
        foreach (var endpoint in closed)
            foreach (var verb in Verbs(endpoint))
            {
                using var response = await client.SendAsync(Request(endpoint, verb, Fill(endpoint, null)));
                if (!SendsToSignIn(response))
                    answered.Add($"{EndpointName.Of(endpoint)} is answered {(int)response.StatusCode}");
            }

        closed.Length.Should().BeGreaterThan(250, "an empty scan would prove nothing");
        KnownViolations.Verify("anonymous-refusal", answered);
    }

    /// <summary>A page opened by a browser may answer with a redirect to the sign-in page; any other redirect is an answer.</summary>
    internal static bool SendsToSignIn(HttpResponseMessage response) =>
        response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
        || response.StatusCode is HttpStatusCode.Redirect && response.Headers.Location is { } target
           && new Uri(new Uri("http://localhost"), target).AbsolutePath is "/oauth/login" or "/api/session/login";

    /// <summary>Every route that names a household is called by the manager of another one.</summary>
    [Fact]
    public async Task A_household_route_refuses_a_member_of_another_household()
    {
        var home = await Household.CreateAsync(app);
        var neighbours = await Household.CreateAsync(app);
        var routes = Except(AccessMatrix.Public, AccessMatrix.Agent, AccessMatrix.Operator)
            .Where(endpoint => endpoint.RoutePattern.Parameters.Any(parameter => parameter.Name == "familyId")).ToArray();
        routes.Length.Should().BeGreaterThan(80, "an empty scan would prove nothing");

        var passed = new List<string>();
        var unproven = new List<string>();
        foreach (var endpoint in routes)
            foreach (var verb in Verbs(endpoint))
            {
                using var response = await neighbours.Manager.Client.SendAsync(Request(endpoint, verb, Fill(endpoint, home.Id)));
                if (AccessCases.IsRefusal(response)) continue;
                (response.IsSuccessStatusCode ? passed : unproven).Add($"{EndpointName.Of(endpoint)} is answered {(int)response.StatusCode}");
            }

        KnownViolations.Verify("household-boundary", passed);
        // The request was rejected for its content, or failed, before the answer could show who may call the route.
        KnownViolations.Verify("household-boundary-unproven", unproven);
    }

    [Fact]
    public async Task The_callers_the_model_excludes_are_refused() =>
        KnownViolations.Verify("access-refusal", await ProblemsAsync((await CasesAsync()).All));

    [Fact]
    public async Task The_callers_the_model_admits_succeed() =>
        KnownViolations.Verify("access-admission", await ProblemsAsync((await CasesAsync()).Admitted));

    private async Task<AccessCases> CasesAsync() => new(await Household.CreateAsync(app), await Household.CreateAsync(app));

    private static async Task<IReadOnlyList<string>> ProblemsAsync(IEnumerable<AccessCase> cases)
    {
        var problems = new List<string>();
        foreach (var item in cases)
            if (await item.RunAsync() is { } problem) problems.Add(problem);
        return problems;
    }

    [Fact]
    public async Task An_audience_narrower_than_the_household_has_a_refusal_case()
    {
        var cases = (await CasesAsync()).All.Select(item => item.Endpoint);

        AccessMatrix.Read().Where(entry => entry.Audience is AccessMatrix.Owner or AccessMatrix.Manager or AccessMatrix.ByRule)
            .Select(entry => entry.Endpoint).Except(cases).Should().BeEmpty("add the caller who must be refused to AccessCases");
    }

    [Fact]
    public void A_declared_rule_exists_in_the_product_model()
    {
        var model = Directory.GetFiles(Path.Combine(RepositoryRoot.Path, "docs", "product", "model"), "*.md", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var narrowed = AccessMatrix.Read().Where(entry => entry.Audience is AccessMatrix.Member or AccessMatrix.Owner or AccessMatrix.Manager or AccessMatrix.ByRule).ToArray();

        narrowed.Should().NotBeEmpty();
        narrowed.Where(entry => !model.Contains(entry.Source)).Select(entry => $"{entry.Endpoint} cites {entry.Source}").Should().BeEmpty();
    }

    private RouteEndpoint[] Except(params string[] audiences)
    {
        var excluded = AccessMatrix.Read().Where(entry => audiences.Contains(entry.Audience)).Select(entry => entry.Endpoint).ToHashSet();
        return [.. app.Endpoints.Where(endpoint => !excluded.Contains(EndpointName.Of(endpoint)))];
    }

    private static IEnumerable<string> Verbs(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"];

    /// <summary>An empty body of the type the endpoint accepts; another type would be refused before the access check.</summary>
    private static HttpRequestMessage Request(RouteEndpoint endpoint, string verb, string path)
    {
        var media = endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.ContentTypes.FirstOrDefault() ?? "application/json";
        return new(new HttpMethod(verb), path) { Content = verb is "GET" or "DELETE" ? null : new StringContent("{}", Encoding.UTF8, media) };
    }

    /// <summary>The route with the given household and a fresh value for every other parameter.</summary>
    internal static string Fill(RouteEndpoint endpoint, Guid? household) =>
        "/" + Parameter().Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), match => match.Groups["name"].Value switch
        {
            "familyId" when household is { } id => id.ToString(),
            "weekStart" => "2027-03-08",
            _ when match.Groups["kind"].Value == "int" => "1",
            _ => Guid.NewGuid().ToString(),
        });

    [GeneratedRegex(@"\{\**(?<name>\w+)(?::(?<kind>\w+))?[^}]*\}")]
    private static partial Regex Parameter();
}
