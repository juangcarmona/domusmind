using System.Net;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.ModelGateway;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>
/// ADR-0028 decisions 3 and 4: the routing stored on the root decides which endpoints may answer, a hosted endpoint is
/// never called for a local-only or document-derived request, every model call is charged to the root budget and the call
/// over budget makes no model call. A call is recorded without its content.
/// </summary>
public sealed class ModelRoutingGatewayTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly EndpointSetting LocalA = new("local-a", "http://upstream-a.test/v1", ["model-a"]);
    private static readonly EndpointSetting HostedA = new("hosted-a", "http://hosted.test/v1", ["model-a"], Kind: "Hosted");

    /// <summary>Stands in for the manager's selection of a hosted provider (ADR-0028 decision 2), which is not built.</summary>
    private sealed class ManagerSelectsHosted(IOptions<ModelGatewayOptions> options, IHostEnvironment environment) : EndpointSelection(options, environment)
    {
        protected override bool ManagerSelected(ModelEndpointOptions endpoint) => true;
    }

    private static EndpointSelection Selection(bool managerSelectsHosted, params ModelEndpointOptions[] endpoints)
    {
        var options = Options.Create(new ModelGatewayOptions { Endpoints = [.. endpoints] });
        var environment = new Microsoft.Extensions.Hosting.Internal.HostingEnvironment { EnvironmentName = "Production" };
        return managerSelectsHosted ? new ManagerSelectsHosted(options, environment) : new EndpointSelection(options, environment);
    }

    private static readonly ModelEndpointOptions Hosted = new() { Name = "hosted-a", BaseUrl = "http://hosted.test/v1", Models = ["model-a"], Kind = EndpointKind.Hosted };
    private static readonly ModelEndpointOptions Local = new() { Name = "local-a", BaseUrl = "http://local.test/v1", Models = ["model-a"] };

    private static Task<AgentApiHost> StartAsync(
        AgentApiDatabase database, FakeUpstream upstream, EndpointSetting[] endpoints, Dictionary<string, string?>? budget = null, bool managerSelectsHosted = false)
    {
        var settings = EndpointSetting.Section(endpoints);
        foreach (var pair in budget ?? []) settings[pair.Key] = pair.Value;
        return AgentApiHost.StartAsync(database, settings: settings, gateway: true,
            configureServices: services =>
            {
                services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => upstream));
                if (managerSelectsHosted) services.AddScoped<EndpointSelection, ManagerSelectsHosted>();
            });
    }

    private async Task<List<object?[]>> RowsAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object?[]>();
        while (await reader.ReadAsync())
        {
            var row = new object?[reader.FieldCount];
            reader.GetValues(row!);
            rows.Add(row.Select(v => v is DBNull ? null : v).ToArray());
        }

        return rows;
    }

    [Fact]
    public void A_local_only_request_never_selects_a_hosted_endpoint_even_when_a_manager_selected_it()
    {
        var selection = Selection(managerSelectsHosted: true, Hosted, Local);

        selection.Select("model-a", "local_only")!.Name.Should().Be("local-a");
        Selection(managerSelectsHosted: true, Hosted).Select("model-a", "local_only").Should().BeNull();
    }

    [Fact]
    public void A_hosted_endpoint_needs_both_the_hosted_allowed_routing_and_a_managers_selection()
    {
        Selection(managerSelectsHosted: true, Hosted, Local).Select("model-a", "hosted_allowed")!.Name.Should().Be("hosted-a");
        Selection(managerSelectsHosted: false, Hosted, Local).Select("model-a", "hosted_allowed")!.Name.Should().Be("local-a");
        Selection(managerSelectsHosted: false, Hosted).Select("model-a", "hosted_allowed").Should().BeNull();
    }

    [Fact]
    public async Task A_document_tool_agent_is_stored_local_only_so_a_hosted_endpoint_is_not_called_before_or_after_the_first_call()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [HostedA], managerSelectsHosted: true);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "What do we know about the boiler?");
        (await RowsAsync("SELECT routing FROM platform.work_items WHERE id=@id", ("id", id))).Single()[0].Should().Be("local_only");
        var claim = (await host.ClaimAsync())!;

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, claim.WorkToken));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await GatewayHost.ErrorCodeAsync(response)).Should().Be(AgentOutcomeCodes.NoAllowedEndpoint);
        upstream.Calls.Should().BeEmpty("a local-only request makes no hosted call");
    }

    [Fact]
    public async Task The_stored_routing_is_what_the_endpoint_reads_so_a_hosted_allowed_root_may_use_a_selected_hosted_endpoint()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [HostedA, LocalA], managerSelectsHosted: true);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        await RowsAsync("UPDATE platform.work_items SET routing='hosted_allowed' WHERE id=@id", ("id", id));
        var claim = (await host.ClaimAsync())!;

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, claim.WorkToken));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        upstream.Calls.Should().ContainSingle().Which.Uri.Host.Should().Be("hosted.test");
    }

    [Fact]
    public async Task A_root_marked_document_derived_is_local_only_for_every_later_call()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [HostedA, LocalA], managerSelectsHosted: true);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        await RowsAsync("UPDATE platform.work_items SET routing='hosted_allowed', document_derived=true WHERE id=@id", ("id", id));
        var claim = (await host.ClaimAsync())!;

        var response = await host.Client.SendAsync(GatewayHost.Chat(host, claim.WorkToken));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        upstream.Calls.Should().ContainSingle().Which.Uri.Host.Should().Be("upstream-a.test");
    }

    [Fact]
    public async Task A_refusal_for_no_allowed_endpoint_makes_no_call_and_spends_no_budget()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [HostedA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);

        (await host.Client.SendAsync(GatewayHost.Chat(host, token))).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        upstream.Calls.Should().BeEmpty();
        (await RowsAsync("SELECT model_calls_used, tokens_used FROM platform.work_budgets WHERE root_id=@id", ("id", item))).Single()
            .Should().Equal(0, 0);
    }

    [Fact]
    public async Task Each_call_is_charged_to_the_root_budget_and_the_call_over_the_limit_is_refused_without_a_model_call()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [LocalA], new() { ["Agents:Budget:ModelCalls"] = "2" });
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);

        var first = await host.Client.SendAsync(GatewayHost.Chat(host, token));
        var second = await host.Client.SendAsync(GatewayHost.Chat(host, token));
        var third = await host.Client.SendAsync(GatewayHost.Chat(host, token));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await GatewayHost.ErrorCodeAsync(third)).Should().Be(AgentOutcomeCodes.BudgetExhausted);
        upstream.Calls.Should().HaveCount(2);
        (await RowsAsync("SELECT model_calls_used, tokens_used FROM platform.work_budgets WHERE root_id=@id", ("id", item))).Single()
            .Should().Equal(2, 20);
        var rows = await GatewayHost.ModelCallsAsync(database);
        rows.Select(r => (string)r["status"]!).Should().Equal("ok", "ok", "budget_exhausted");
        rows[2]["endpoint_name"].Should().BeNull();
    }

    [Fact]
    public async Task A_spent_token_budget_refuses_the_next_call()
    {
        var upstream = FakeUpstream.Answering();
        await using var host = await StartAsync(database, upstream, [LocalA], new() { ["Agents:Budget:Tokens"] = "10" });
        var (token, _) = await GatewayHost.ClaimedWorkAsync(host);

        (await host.Client.SendAsync(GatewayHost.Chat(host, token))).StatusCode.Should().Be(HttpStatusCode.OK);
        var refused = await host.Client.SendAsync(GatewayHost.Chat(host, token));

        refused.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        upstream.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task A_failed_upstream_call_still_counts_as_a_call_and_nothing_about_the_content_is_recorded()
    {
        var marker = $"prompt-{Guid.NewGuid():N}";
        var failing = new FakeUpstream((_, _) => Task.FromResult(FakeUpstream.Json(HttpStatusCode.InternalServerError, "{}")));
        await using var host = await StartAsync(database, failing, [LocalA]);
        var (token, item) = await GatewayHost.ClaimedWorkAsync(host);

        (await host.Client.SendAsync(GatewayHost.Chat(host, token, content: marker))).StatusCode.Should().Be(HttpStatusCode.BadGateway);

        (await RowsAsync("SELECT model_calls_used FROM platform.work_budgets WHERE root_id=@id", ("id", item))).Single()[0].Should().Be(1);
        JsonSerializer.Serialize(await GatewayHost.ModelCallsAsync(database)).Should().NotContain(marker);
    }
}
