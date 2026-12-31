using DomusMind.Modules.Platform.Requests;
using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Controllers;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Removals.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Platform;

public sealed class HouseholdAgentAvailabilityTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string FixturePath = "/fixture/household-agent-availability";

    [Fact]
    public async Task Internal_command_requires_an_adult_to_stop_and_a_manager_to_restart()
    {
        await using var host = await StartAsync();
        using var anonymous = await host.Client.PostAsJsonAsync(FixturePath, new { agent = "owl", enabled = false });
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var outsider = await SetAsync(host, AgentApiHost.Outsider, enabled: false);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var child = await SetAsync(host, AgentApiHost.Carol, enabled: false);
        child.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var stopped = await SetAsync(host, AgentApiHost.Brian, enabled: false);
        stopped.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await OpenForProposalsAsync(host, AgentApiHost.Household)).Should().BeFalse();
        (await OpenForProposalsAsync(host, AgentApiHost.OtherHousehold)).Should().BeTrue();
        (await CanCommitProposalAsync(host, AgentApiHost.Household)).Should().BeFalse();
        (await CanCommitProposalAsync(host, AgentApiHost.OtherHousehold)).Should().BeTrue();
        (await CatalogueAsync(host, AgentApiHost.Brian)).Should().OnlyContain(agent => !agent.Enabled);
        (await CatalogueAsync(host, AgentApiHost.Carol)).Should().OnlyContain(agent => agent.Enabled);
        using var adultStart = await SetAsync(host, AgentApiHost.Brian, enabled: true);
        adultStart.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var requestWhileStopped = await SubmitAsync(host, AgentApiHost.Alice);
        requestWhileStopped.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var otherHousehold = await SubmitAsync(host, AgentApiHost.Carol);
        otherHousehold.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var managerStart = await SetAsync(host, AgentApiHost.Alice, enabled: true);
        managerStart.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await OpenForProposalsAsync(host, AgentApiHost.Household)).Should().BeTrue();
        (await CanCommitProposalAsync(host, AgentApiHost.Household)).Should().BeTrue();
        (await CatalogueAsync(host, AgentApiHost.Brian)).Should().OnlyContain(agent => agent.Enabled);
        using var freshRequest = await SubmitAsync(host, AgentApiHost.Brian);
        freshRequest.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Internal_all_command_restarts_agents_individually_stopped_before_the_household_stop()
    {
        await using var host = await StartAsync();
        using var malformed = await SetAsync(host, AgentApiHost.Brian, enabled: false, agent: null);
        malformed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var ambiguous = await SetAsync(host, AgentApiHost.Brian, enabled: false, all: true);
        ambiguous.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var stoppedSpecialist = await SetAsync(host, AgentApiHost.Brian, enabled: false, agent: "beaver");
        stoppedSpecialist.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _maintenance.Households.Should().BeEmpty("one agent is not all of them");

        using var stoppedAll = await SetAsync(host, AgentApiHost.Brian, enabled: false, agent: null, all: true);
        stoppedAll.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await CatalogueAsync(host, AgentApiHost.Brian)).Should().OnlyContain(agent => !agent.Enabled);
        (await CatalogueAsync(host, AgentApiHost.Carol)).Should().OnlyContain(agent => agent.Enabled);

        using var adultStart = await SetAsync(host, AgentApiHost.Brian, enabled: true, agent: null, all: true);
        adultStart.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var restartedOwl = await SetAsync(host, AgentApiHost.Alice, enabled: true);
        restartedOwl.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await CatalogueAsync(host, AgentApiHost.Brian)).Should().ContainSingle(agent => agent.Enabled && agent.Id == "owl")
            .And.ContainSingle(agent => !agent.Enabled && agent.Id == "beaver");

        using var restartedAll = await SetAsync(host, AgentApiHost.Alice, enabled: true, agent: null, all: true);
        restartedAll.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _maintenance.Households.Should().ContainSingle("the schedules of the operator stop with all the agents, and starting them does not start the schedules");
        (await CatalogueAsync(host, AgentApiHost.Brian)).Should().OnlyContain(agent => agent.Enabled);
    }

    private readonly StoppedMaintenance _maintenance = new();

    private sealed class StoppedMaintenance : DomusMind.Modules.Operation.Contracts.IScheduledMaintenance
    {
        public List<Guid> Households { get; } = [];

        public Task StopAsync(Guid familyId, CancellationToken cancellationToken)
        {
            Households.Add(familyId);
            return Task.CompletedTask;
        }
    }

    private Task<AgentApiHost> StartAsync() => AgentApiHost.StartAsync(database,
        configureServices: services =>
        {
            services.AddSingleton<IRemovalLedger>(new PersonalAgentTestLedger());
            services.AddSingleton<DomusMind.Modules.Operation.Contracts.IScheduledMaintenance>(_maintenance);
            services.AddControllers().AddApplicationPart(typeof(FamilyAgentsController).Assembly);
        },
        configureApp: app =>
        {
            app.MapPost(FixturePath, async (SetHouseholdAgentAvailability.Command input, ICommandDispatcher dispatcher, CancellationToken ct) =>
                (await dispatcher.Dispatch(input, ct)).ToHttp(_ => Results.NoContent())).RequireAuthorization();
            app.MapControllers();
            return Task.CompletedTask;
        });

    private static async Task<FamilyAgentModel[]> CatalogueAsync(AgentApiHost host, Guid user)
    {
        using var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agents", user));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var agents = await response.Content.ReadFromJsonAsync<FamilyAgentModel[]>();
        agents.Should().NotBeNullOrEmpty();
        return agents!;
    }

    private async Task<bool> CanCommitProposalAsync(AgentApiHost host, Guid household)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IHouseholdProposalAdmission>()
            .LockDecisionAsync(household, transaction, CancellationToken.None);
    }

    private static async Task<bool> OpenForProposalsAsync(AgentApiHost host, Guid household)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IHouseholdProposalAdmission>()
            .IsOpenAsync(household, CancellationToken.None);
    }

    private static Task<HttpResponseMessage> SetAsync(AgentApiHost host, Guid user, bool enabled, string? agent = "owl", bool all = false) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, FixturePath, user, new { agent, enabled, all }));

    private static Task<HttpResponseMessage> SubmitAsync(AgentApiHost host, Guid user) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", user, new { text = "Help me plan", childDisclosureRevision = user == AgentApiHost.Carol ? ChildChatDisclosure.For("en").Revision : null }));
}
