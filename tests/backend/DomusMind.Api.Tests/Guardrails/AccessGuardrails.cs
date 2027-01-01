using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.OpenApi.Models;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Who may call each endpoint: declared in architecture/endpoint-access.txt and checked with real requests (#574).</summary>
[Collection(ComposedAppCollection.Name)]
public sealed partial class AccessGuardrails(ComposedApp app)
{
    internal static readonly string[] Rules = ["anonymous-refusal", "role-refusal", "access-refusal", "access-admission", "household-boundary", "household-boundary-unproven"];

    internal static readonly string[] AgentPolicies = ["AgentHostWork", "AgentHostClaim"];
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

    /// <summary>An endpoint that exists only outside Development would escape every request these guardrails send.</summary>
    [Fact]
    public async Task Production_maps_the_same_endpoints_with_the_same_authorization()
    {
        static string Describe(RouteEndpoint endpoint) =>
            $"{EndpointName.Of(endpoint)} [{string.Join(',', endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(data => data.Policy ?? "signed in"))}]" +
            (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null ? "" : " open");

        (await app.ProductionEndpointsAsync()).Select(Describe).Should().BeEquivalentTo(app.Endpoints.Select(Describe));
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
        var answered = new List<KnownViolations.Finding>();
        foreach (var endpoint in closed)
            foreach (var verb in Verbs(endpoint))
            {
                using var response = await client.SendAsync(Request(endpoint, verb, Fill(endpoint, null), "{}"));
                if (!SendsToSignIn(response))
                    answered.Add(new(EndpointName.Of(endpoint), $"is answered {(int)response.StatusCode}"));
            }

        closed.Length.Should().BeGreaterThan(250, "an empty scan would prove nothing");
        KnownViolations.Verify("anonymous-refusal", answered);
    }

    /// <summary>A page opened by a browser may answer with a redirect to the sign-in page; any other redirect is an answer.</summary>
    internal static bool SendsToSignIn(HttpResponseMessage response) =>
        response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
        || response.StatusCode is HttpStatusCode.Redirect && response.Headers.Location is { } target
           && new Uri(new Uri("http://localhost"), target).AbsolutePath is "/oauth/login" or "/api/session/login";

    /// <summary>A person of the household is neither the platform operator nor a work item, whatever the policy is called.</summary>
    [Fact]
    public async Task Operator_and_agent_endpoints_refuse_the_people_of_a_household()
    {
        var home = await Household.CreateAsync(app);
        var reserved = AccessMatrix.Read().Where(entry => entry.Audience is AccessMatrix.Operator or AccessMatrix.Agent).Select(entry => entry.Endpoint).ToHashSet();
        var answered = new List<KnownViolations.Finding>();
        foreach (var endpoint in app.Endpoints.Where(endpoint => reserved.Contains(EndpointName.Of(endpoint))))
            foreach (var person in new[] { home.Manager, home.Child })
            {
                using var response = await person.Client.SendAsync(Request(endpoint, Verbs(endpoint).First(), Fill(endpoint, home.Id), "{}"));
                if (!DeniesAccess(response)) answered.Add(new(EndpointName.Of(endpoint), $"is answered {(int)response.StatusCode}"));
            }

        reserved.Count.Should().BeGreaterThan(50, "an empty scan would prove nothing");
        KnownViolations.Verify("role-refusal", answered);
    }

    /// <summary>
    /// Every operation that names a household, in the path, the query or the body, gets the same request from the manager of another
    /// household and from its own. "Not found" or "invalid" is a refusal only when its own manager is answered differently: otherwise
    /// the answer is about the request and says nothing about who may call.
    /// </summary>
    [Fact]
    public async Task An_operation_on_a_household_refuses_a_member_of_another_household()
    {
        var home = await Household.CreateAsync(app);
        var neighbours = await Household.CreateAsync(app);
        var document = ApiContractGuardrail.Document(app);
        var probed = 0;
        var passed = new List<KnownViolations.Finding>();
        var unproven = new List<KnownViolations.Finding>();
        foreach (var endpoint in Except(AccessMatrix.Public, AccessMatrix.Agent, AccessMatrix.Operator))
        {
            var operation = ApiContractGuardrail.OperationOf(document, endpoint);
            if (!NamesHousehold(endpoint) && (operation is null || !SampleRequests.NamesHousehold(document, operation))) continue;
            probed++;
            var path = Fill(endpoint, home.Id) + Query(operation, home.Id);
            var body = SampleRequests.Body(document, operation, home.Id);
            using var stranger = await neighbours.Manager.Client.SendAsync(Request(endpoint, Verbs(endpoint).First(), path, body), HttpCompletionOption.ResponseHeadersRead);
            if (DeniesAccess(stranger)) continue;
            if (stranger.IsSuccessStatusCode)
            {
                passed.Add(new(EndpointName.Of(endpoint), $"is answered {(int)stranger.StatusCode}"));
                continue;
            }

            using var insider = await home.Manager.Client.SendAsync(Request(endpoint, Verbs(endpoint).First(), path, body), HttpCompletionOption.ResponseHeadersRead);
            if (stranger.StatusCode is not HttpStatusCode.NotFound || insider.StatusCode is HttpStatusCode.NotFound)
                unproven.Add(new(EndpointName.Of(endpoint), $"answers {(int)stranger.StatusCode} to a stranger and {(int)insider.StatusCode} to its own manager"));
        }

        probed.Should().BeGreaterThan(110, "an empty scan would prove nothing");
        KnownViolations.Verify("household-boundary", passed);
        KnownViolations.Verify("household-boundary-unproven", unproven);
    }

    internal static bool DeniesAccess(HttpResponseMessage response) =>
        response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

    private static bool NamesHousehold(RouteEndpoint endpoint) =>
        endpoint.RoutePattern.Parameters.Any(parameter => SampleRequests.IsHousehold(parameter.Name));

    private static string Query(OpenApiOperation? operation, Guid household)
    {
        var values = operation?.Parameters.Where(parameter => parameter.In == ParameterLocation.Query && (parameter.Required || SampleRequests.IsHousehold(parameter.Name)))
            .Select(parameter => $"{parameter.Name}={(SampleRequests.IsHousehold(parameter.Name) ? household : parameter.Schema.Format == "uuid" ? Guid.NewGuid() : parameter.Schema.Type == "integer" ? 1 : "2027-03-08")}").ToArray() ?? [];
        return values.Length == 0 ? "" : "?" + string.Join('&', values);
    }

    /// <summary>Anything about one household is never open to everybody, whatever the declaration says.</summary>
    [Fact]
    public void A_public_endpoint_names_no_household()
    {
        var open = AccessMatrix.Read().Where(entry => entry.Audience == AccessMatrix.Public).Select(entry => entry.Endpoint).ToHashSet();
        var document = ApiContractGuardrail.Document(app);

        app.Endpoints.Where(endpoint => open.Contains(EndpointName.Of(endpoint)))
            .Where(endpoint => NamesHousehold(endpoint) || ApiContractGuardrail.OperationOf(document, endpoint) is { } operation && SampleRequests.NamesHousehold(document, operation))
            .Select(EndpointName.Of).Should().BeEmpty();
    }

    /// <summary>architecture/refusal-cases.txt lists every refusal that is tested. The shrink script refuses to lose one.</summary>
    [Fact]
    public async Task The_tested_refusals_are_listed()
    {
        var listed = File.ReadAllLines(Path.Combine(RepositoryRoot.Path, "architecture", "refusal-cases.txt")).Where(line => line.Length > 0 && !line.StartsWith('#'));

        var tested = (await CasesAsync()).All.Select(item => item.Subject).ToArray();
        KnownViolations.Record("refusal-cases", [.. tested.Order(StringComparer.Ordinal).Select(subject => new KnownViolations.Finding(subject, ""))]);

        tested.Should().BeEquivalentTo(listed, "add a new case to architecture/refusal-cases.txt");
    }

    [Fact]
    public async Task The_callers_the_model_excludes_are_refused() =>
        KnownViolations.Verify("access-refusal", await ProblemsAsync((await CasesAsync()).All));

    [Fact]
    public async Task The_callers_the_model_admits_succeed() =>
        KnownViolations.Verify("access-admission", await ProblemsAsync((await CasesAsync()).Admitted));

    private async Task<AccessCases> CasesAsync() => new(await Household.CreateAsync(app), await Household.CreateAsync(app));

    private static async Task<IReadOnlyList<KnownViolations.Finding>> ProblemsAsync(IEnumerable<AccessCase> cases)
    {
        var problems = new List<KnownViolations.Finding>();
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
        narrowed.Where(entry => !entry.Source.StartsWith("BR-", StringComparison.Ordinal) || !model.Contains(entry.Source)).Select(entry => $"{entry.Endpoint} cites {entry.Source}").Should().BeEmpty();
    }

    private RouteEndpoint[] Except(params string[] audiences)
    {
        var excluded = AccessMatrix.Read().Where(entry => audiences.Contains(entry.Audience)).Select(entry => entry.Endpoint).ToHashSet();
        return [.. app.Endpoints.Where(endpoint => !excluded.Contains(EndpointName.Of(endpoint)))];
    }

    private static IEnumerable<string> Verbs(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"];

    /// <summary>A body of the type the endpoint accepts; another type would be refused before the access check.</summary>
    private static HttpRequestMessage Request(RouteEndpoint endpoint, string verb, string path, string body)
    {
        var media = endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.ContentTypes.FirstOrDefault() ?? "application/json";
        return new(new HttpMethod(verb), path) { Content = verb is "GET" or "DELETE" ? null : new StringContent(body, Encoding.UTF8, media) };
    }

    /// <summary>The route with the given household and a fresh value for every other parameter.</summary>
    internal static string Fill(RouteEndpoint endpoint, Guid? household) =>
        "/" + Parameter().Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), match => match.Groups["name"].Value switch
        {
            "familyId" or "householdId" when household is { } id => id.ToString(),
            "weekStart" => "2027-03-08",
            _ when match.Groups["kind"].Value is "int" or "long" => "1",
            _ => Guid.NewGuid().ToString(),
        });

    [GeneratedRegex(@"\{\**(?<name>\w+)(?::(?<kind>\w+))?[^}]*\}")]
    private static partial Regex Parameter();
}
