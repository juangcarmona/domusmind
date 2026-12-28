using System.Net.Http.Json;
using System.Net;
using DomusMind.Agents.Contracts;
using FluentAssertions;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// Automatic activation starts off and only the operator turns it on (BR-SKILL-ACTIVATION). The host reads the switch from the item
/// it claims, so a change takes effect on the next skill work and no configuration value can turn it on.
/// </summary>
public sealed class SkillActivationSwitchEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static async Task<bool> SwitchSeenByHostAsync(AgentApiHost host) =>
        SkillApi.InputOf(await SkillApi.ProposeAndClaimAsync(host)).GetProperty("autoActivation").GetBoolean();

    [Fact]
    public async Task The_switch_starts_off()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }

    [Fact]
    public async Task The_operator_cannot_turn_it_on_without_reviewed_verifier_evidence()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var on = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Operator, true));

        on.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }

    [Fact]
    public async Task A_review_record_cannot_opt_in_without_the_owner_action()
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: SkillApi.ReviewedVerifierSettings());

        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_old_opt_in_cannot_enable_the_current_review_record(bool legacy)
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: SkillApi.ReviewedVerifierSettings());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            db.Settings.Add(new PlatformSetting
            {
                Key = "skills.auto_activation",
                Value = legacy ? "on" : $"on:{SkillApi.Hex('a')}",
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = AgentApiHost.Operator,
            });
            await db.SaveChangesAsync();
        }

        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }

    [Fact]
    public async Task The_owner_turns_it_on_and_off_and_the_next_skill_work_shows_it()
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: SkillApi.ReviewedVerifierSettings());

        var on = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Operator, true));
        var seenOn = await SwitchSeenByHostAsync(host);
        var off = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Operator, false));
        var seenOff = await SwitchSeenByHostAsync(host);

        on.StatusCode.Should().Be(HttpStatusCode.OK);
        seenOn.Should().BeTrue();
        off.StatusCode.Should().Be(HttpStatusCode.OK);
        seenOff.Should().BeFalse();
    }

    [Fact]
    public async Task Nobody_else_can_turn_it_on_and_it_stays_off()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var manager = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Alice, true));
        var member = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Brian, true));
        var outsider = await host.Client.SendAsync(SkillApi.SetSwitch(host, AgentApiHost.Outsider, true));
        var anonymous = await host.Client.PutAsJsonAsync("/api/platform/skill-activation", new { enabled = true });

        manager.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }

    [Fact]
    public async Task A_configuration_value_cannot_turn_it_on()
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: new Dictionary<string, string?>
        {
            ["Platform:Skills:AutoActivation"] = "true",
            ["Platform:AutoActivation"] = "true",
            ["Agents:AutoActivation"] = "true",
        });

        (await SwitchSeenByHostAsync(host)).Should().BeFalse();
    }
}
