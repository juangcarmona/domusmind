using System.Net;
using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    public async Task Private_application_refuses_other_owners_and_family_work_and_grants_no_household_tools()
    {
        await using var world = await PreparationWorld.CreateAsync();
        await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid());
        (await world.ReadApplicationAsync(preview.Id)).Preview.Should().Be(preview);
        var owner = world.User.UserId;
        world.User.UserId = Guid.NewGuid();
        await world.Invoking(w => w.ReadApplicationAsync(preview.Id)).Should().ThrowAsync<OperationException>()
            .Where(e => e.Code == OperationCodes.ApplicationForbidden);
        await world.Invoking(w => w.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest)).Should().ThrowAsync<OperationException>();
        await world.Invoking(w => w.ProposeApplicationAsync(Guid.NewGuid())).Should().ThrowAsync<OperationException>();
        world.User.UserId = owner;
        (await world.ReadApplicationAsync(preview.Id)).Preview.Should().Be(preview);
        await world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest);
        var machine = await world.ClaimAsync();
        var family = machine with { Kind = "agent-request", Agent = "owl" };
        (await world.RequestApplicationAsync(family)).Status.Should().Be("Refused");
        await world.AssertApplicationHasNoHouseholdToolsAsync(machine);
        await using var operation = world.Operation();
        (await operation.Executions.CountAsync()).Should().Be(1, "only the completed preparation exists; refused family work cannot launch application");
        (await world.ReadAsync(world.ApplicationPreparationId)).Review!.ArtifactSha256.Should().Be(world.ApplicationArtifact);
    }

    private sealed partial class PreparationWorld
    {
        internal async Task<RepositoryApplicationRequestView> ReadApplicationAsync(Guid id)
        {
            await using var scope = new PreparationScope(this);
            return await new ReadRepositoryApplication.Handler(User, ApplicationProfiles, scope.Applications, scope.Evidence,
                scope.Operation, new RepositoryApplicationWorkAccess(scope.Queue),
                new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), Clock)
                .Handle(new(id), default);
        }

        internal async Task AssertApplicationHasNoHouseholdToolsAsync(AgentPrincipal machine)
        {
            await using var scope = new PreparationScope(this);
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Services.AddAuthentication();
            builder.Services.AddAuthorization(options => options.AddPolicy(AgentHostAuth.WorkPolicy, policy => policy.RequireAuthenticatedUser()));
            builder.Services.AddSingleton<IAgentAuthority>(scope.Authority);
            await using var app = builder.Build();
            // Only the authenticated work-token subject is a stand-in. Principal derivation and route/tool filters are production code.
            app.Use(async (http, next) =>
            {
                http.User = new(new ClaimsIdentity([new(AgentWorkAccess.ItemClaim, machine.ItemId.ToString()),
                    new(AgentWorkAccess.GenerationClaim, machine.Generation.ToString())], "synthetic-work-token"));
                await next(http);
            });
            app.UseAuthorization();
            var routes = app.MapAgentRoutes().MapWorkItemRoutes();
            var entered = new List<string>();
            foreach (var tool in new[] { RepositoryApplicationWork.Tool, ToolNames.ReadAgenda, ToolNames.ReadShopping, ToolNames.ReadHome })
                routes.MapGet("/boundary/" + tool, () => { entered.Add(tool); return Results.Ok(); }).RequireTool(tool);
            await app.StartAsync();
            using var client = app.GetTestClient();
            using var allowed = await client.GetAsync($"/api/agent/work/{machine.ItemId}/boundary/{RepositoryApplicationWork.Tool}");
            allowed.StatusCode.Should().Be(HttpStatusCode.OK, "the real claimed machine work is admitted on its own tool");
            foreach (var tool in new[] { ToolNames.ReadAgenda, ToolNames.ReadShopping, ToolNames.ReadHome })
            {
                using var denied = await client.GetAsync($"/api/agent/work/{machine.ItemId}/boundary/{tool}");
                denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            }
            entered.Should().Equal(RepositoryApplicationWork.Tool);
            await app.StopAsync();
        }
    }
}
